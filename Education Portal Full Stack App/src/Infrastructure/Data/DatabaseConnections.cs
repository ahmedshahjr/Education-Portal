using EducationPortal.Shared;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace EducationPortal.Infrastructure.Data;

/// <summary>
/// The two database identities (SEC-CFG-04, ADR-026). The application's requests connect as <see cref="RuntimeRole"/>, a role
/// that is not a superuser, does not bypass row-level security and owns no table, so the tenant policies apply to every
/// request. The owner connection (<c>ConnectionStrings:EducationPortalMigrations</c>) runs the migrations, the role
/// provisioning and the development seed only.
/// </summary>
public static class DatabaseConnections
{
    /// <summary>The restricted role the application connects as. It has no DDL rights and reads its tenant only through RLS.</summary>
    public const string RuntimeRole = "education_portal_app";

    /// <summary>The configuration key of the password of <see cref="RuntimeRole"/> (development and tests only).</summary>
    public const string RuntimePasswordKey = "Database:RuntimePassword";

    /// <summary>
    /// The connection string for the application's requests. When the owner connection is configured (Development and the
    /// tests), the string is derived from it with the runtime role's user and <see cref="RuntimePasswordKey"/>, so the owner
    /// can never be used for requests by accident. Otherwise the configured <c>ConnectionStrings:EducationPortalDb</c> is used:
    /// a deployed host sets it to the runtime role, and the default in appsettings names that role without a password.
    /// </summary>
    public static string Runtime(IConfiguration configuration)
    {
        var owner = Owner(configuration);
        if (owner is null)
        {
            var configured = configuration.GetConnectionString(Services.Database);
            return string.IsNullOrWhiteSpace(configured)
                ? throw new InvalidOperationException($"Connection string '{Services.Database}' is not set.")
                : configured;
        }

        var password = configuration[RuntimePasswordKey];
        if (string.IsNullOrEmpty(password))
        {
            throw new InvalidOperationException(
                $"'{RuntimePasswordKey}' must be set when the application connects through '{Services.DatabaseMigrationsConnection}'.");
        }

        return DeriveRuntime(owner, password);
    }

    /// <summary>The owner connection, or null when it is not configured (a deployed host has no owner connection).</summary>
    public static string? Owner(IConfiguration configuration)
    {
        var owner = configuration.GetConnectionString(Services.DatabaseMigrationsConnection);
        return string.IsNullOrWhiteSpace(owner) ? null : owner;
    }

    /// <summary>Replaces the user and password of an owner connection string with the runtime role's.</summary>
    public static string DeriveRuntime(string ownerConnection, string runtimePassword)
    {
        var builder = new NpgsqlConnectionStringBuilder(ownerConnection)
        {
            Username = RuntimeRole,
            Password = runtimePassword,
        };

        return builder.ConnectionString;
    }
}
