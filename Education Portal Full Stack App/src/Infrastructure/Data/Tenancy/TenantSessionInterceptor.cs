using System.Data.Common;
using System.Runtime.CompilerServices;
using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EducationPortal.Infrastructure.Data.Tenancy;

/// <summary>
/// Tells PostgreSQL which tenant the current request works for (ADR-026). Two session settings are read by the row-level
/// security policies: <c>app.tenant_id</c> (the current tenant, or empty when there is none, which matches no tenant-owned
/// row) and <c>app.tenant_bypass</c> (<c>on</c> only for a master session or an open <see cref="TenantSystemScope"/>).
/// </summary>
/// <remarks>
/// The settings are set when a connection opens and again before a command runs whenever the request's tenant has changed
/// since they were last set (<see cref="TenantCommandInterceptor"/>), so a request that switches tenant mid-way, such as a
/// sign-in on the master domain for a school, never reads with an earlier tenant's settings. Inside a transaction the
/// settings are set for that transaction only, because a rolled-back transaction would otherwise undo a session setting
/// that the cache still counts as applied.
/// </remarks>
public sealed class TenantSessionSync(ICurrentTenant tenant, TenantSystemScope systemScope)
{
    /// <summary>The session setting that holds the current tenant id.</summary>
    public const string TenantSetting = "app.tenant_id";

    /// <summary>The session setting that lifts the row-level security for a master session or a system scope.</summary>
    public const string BypassSetting = "app.tenant_bypass";

    private const string SetCommand =
        "SELECT set_config('app.tenant_id', @tenant, @local), set_config('app.tenant_bypass', @bypass, @local)";

    /// <summary>The settings last set for the session of each connection (outside a transaction).</summary>
    private static readonly ConditionalWeakTable<DbConnection, Applied> AppliedByConnection = new();

    private sealed record Applied(string Tenant, string Bypass);

    /// <summary>Sets the settings for a connection that has just opened.</summary>
    public void Force(DbConnection connection)
    {
        var (tenantValue, bypass) = Wanted();
        Set(connection, transaction: null, tenantValue, bypass);
    }

    /// <summary>The asynchronous form of <see cref="Force"/>.</summary>
    public async Task ForceAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        var (tenantValue, bypass) = Wanted();
        await using var command = CreateCommand(connection, transaction: null, tenantValue, bypass, local: false);
        await command.ExecuteNonQueryAsync(cancellationToken);
        Remember(connection, transaction: null, tenantValue, bypass);
    }

    /// <summary>Sets the settings before a command runs, if they differ from those already set for the connection.</summary>
    public void Ensure(DbConnection connection, DbTransaction? transaction)
    {
        var (tenantValue, bypass) = Wanted();
        if (IsApplied(connection, tenantValue, bypass, transaction))
        {
            return;
        }

        Set(connection, transaction, tenantValue, bypass);
    }

    /// <summary>The asynchronous form of <see cref="Ensure"/>.</summary>
    public async Task EnsureAsync(DbConnection connection, DbTransaction? transaction, CancellationToken cancellationToken)
    {
        var (tenantValue, bypass) = Wanted();
        if (IsApplied(connection, tenantValue, bypass, transaction))
        {
            return;
        }

        await using var command = CreateCommand(connection, transaction, tenantValue, bypass, local: transaction is not null);
        await command.ExecuteNonQueryAsync(cancellationToken);
        Remember(connection, transaction, tenantValue, bypass);
    }

    private (string TenantValue, string Bypass) Wanted()
    {
        // Outside a resolved tenant the setting is empty, which matches no tenant-owned row (fail closed).
        var tenantValue = tenant.IsResolved ? tenant.TenantId.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
        var bypass = tenant.BypassesTenantFilters || systemScope.IsActive ? "on" : "off";
        return (tenantValue, bypass);
    }

    private static bool IsApplied(DbConnection connection, string tenantValue, string bypass, DbTransaction? transaction) =>
        // Inside a transaction the settings are always set again, because they are local to it.
        transaction is null
        && AppliedByConnection.TryGetValue(connection, out var applied)
        && applied.Tenant == tenantValue
        && applied.Bypass == bypass;

    private static void Set(DbConnection connection, DbTransaction? transaction, string tenantValue, string bypass)
    {
        using var command = CreateCommand(connection, transaction, tenantValue, bypass, local: transaction is not null);
        command.ExecuteNonQuery();
        Remember(connection, transaction, tenantValue, bypass);
    }

    private static void Remember(DbConnection connection, DbTransaction? transaction, string tenantValue, string bypass)
    {
        // A local setting ends with its transaction, so only a session setting is remembered.
        if (transaction is null)
        {
            AppliedByConnection.AddOrUpdate(connection, new Applied(tenantValue, bypass));
        }
    }

    private static DbCommand CreateCommand(DbConnection connection, DbTransaction? transaction, string tenantValue, string bypass, bool local)
    {
        var command = connection.CreateCommand();
        command.CommandText = SetCommand;
        command.Transaction = transaction;

        var tenantParameter = command.CreateParameter();
        tenantParameter.ParameterName = "tenant";
        tenantParameter.Value = tenantValue;
        command.Parameters.Add(tenantParameter);

        var bypassParameter = command.CreateParameter();
        bypassParameter.ParameterName = "bypass";
        bypassParameter.Value = bypass;
        command.Parameters.Add(bypassParameter);

        var localParameter = command.CreateParameter();
        localParameter.ParameterName = "local";
        localParameter.Value = local;
        command.Parameters.Add(localParameter);

        return command;
    }
}

/// <summary>Sets the tenant settings when a connection opens (ADR-026). Pooled connections are set again on every open.</summary>
public sealed class TenantSessionInterceptor(TenantSessionSync sync) : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        ArgumentNullException.ThrowIfNull(connection);
        sync.Force(connection);
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await sync.ForceAsync(connection, cancellationToken);
    }
}

/// <summary>
/// Sets the tenant settings before each command, when the request's tenant has changed since the connection last set them
/// (ADR-026). Without this a request that switches tenant mid-way would read with the earlier tenant's settings.
/// </summary>
public sealed class TenantCommandInterceptor(TenantSessionSync sync) : DbCommandInterceptor
{
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        sync.Ensure(command.Connection!, command.Transaction);
        return result;
    }

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        await sync.EnsureAsync(command.Connection!, command.Transaction, cancellationToken);
        return result;
    }

    public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        sync.Ensure(command.Connection!, command.Transaction);
        return result;
    }

    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        await sync.EnsureAsync(command.Connection!, command.Transaction, cancellationToken);
        return result;
    }

    public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        sync.Ensure(command.Connection!, command.Transaction);
        return result;
    }

    public override async ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        await sync.EnsureAsync(command.Connection!, command.Transaction, cancellationToken);
        return result;
    }
}
