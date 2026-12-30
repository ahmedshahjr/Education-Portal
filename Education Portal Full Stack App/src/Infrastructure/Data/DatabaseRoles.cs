using Npgsql;

namespace EducationPortal.Infrastructure.Data;

/// <summary>
/// Creates and grants the restricted runtime role (<see cref="DatabaseConnections.RuntimeRole"/>) on every feature schema,
/// as the database owner. It is idempotent: it runs after each migration, creates the role once, sets its password from
/// configuration and grants the table rights that the application needs (SEC-AUTHZ-12, SEC-CFG-04).
/// </summary>
/// <remarks>
/// The role never owns a table, so row-level security always applies to it. Audit tables are append-only for the role
/// (SEC-LOG-05, ADR-016) and the enum lookup tables are read only, because they are seeded by migrations.
/// </remarks>
public static class DatabaseRoles
{
    private const string FullTableRights = "SELECT, INSERT, UPDATE, DELETE";
    private const string AppendOnlyRights = "SELECT, INSERT";
    private const string ReadOnlyRights = "SELECT";

    /// <summary>The table rights of the runtime role per schema. A schema not listed here is not granted to it.</summary>
    private static readonly IReadOnlyDictionary<string, string> RightsBySchema = new Dictionary<string, string>
    {
        [DatabaseSchemas.Identity] = FullTableRights,
        [DatabaseSchemas.Access] = FullTableRights,
        [DatabaseSchemas.Schools] = FullTableRights,
        [DatabaseSchemas.Modules] = FullTableRights,
        [DatabaseSchemas.Billing] = FullTableRights,
        [DatabaseSchemas.Admissions] = FullTableRights,
        [DatabaseSchemas.Academics] = FullTableRights,
        [DatabaseSchemas.Communication] = FullTableRights,
        [DatabaseSchemas.Accounting] = FullTableRights,
        [DatabaseSchemas.Fees] = FullTableRights,
        [DatabaseSchemas.Integrations] = FullTableRights,
        [DatabaseSchemas.Attendance] = FullTableRights,
        [DatabaseSchemas.Lms] = FullTableRights,
        [DatabaseSchemas.Exams] = FullTableRights,
        [DatabaseSchemas.Transport] = FullTableRights,
        [DatabaseSchemas.Hostel] = FullTableRights,
        [DatabaseSchemas.Sync] = AppendOnlyRights,
        [DatabaseSchemas.Audit] = AppendOnlyRights,
        [DatabaseSchemas.Lookups] = ReadOnlyRights,
    };

    /// <summary>
    /// Column-level updates on an append-only table: the accountant's resolution of a dual-payment conflict (EDP-22) is the
    /// only change the runtime role makes to it. The row, the amounts and the receipt stay append-only.
    /// </summary>
    private static readonly (string Schema, string Table, string Columns)[] ColumnUpdates =
    [
        // The audit columns of BaseAuditableEntity change with the resolution, so they are granted with it.
        (DatabaseSchemas.Sync, "DualPaymentConflicts", "\"Resolution\", \"ResolutionReason\", \"ResolvedAt\", \"LastModified\", \"LastModifiedBy\""),
    ];

    /// <summary>Creates or updates the runtime role with its password and grants. Runs as the owner connection only.</summary>
    public static async Task ProvisionRuntimeRoleAsync(string ownerConnection, string runtimePassword, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(runtimePassword);

        await using var connection = new NpgsqlConnection(ownerConnection);
        await connection.OpenAsync(cancellationToken);

        var role = DatabaseConnections.RuntimeRole;
        var literal = "'" + runtimePassword.Replace("'", "''", StringComparison.Ordinal) + "'";

        await ExecuteAsync(connection,
            $"""
            DO $$
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = '{role}') THEN
                    CREATE ROLE {role};
                END IF;
            END $$;
            """,
            cancellationToken);

        // Never a superuser, never a bypass of row-level security, never allowed to create roles or databases.
        await ExecuteAsync(connection,
            $"ALTER ROLE {role} LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEDB NOCREATEROLE NOINHERIT PASSWORD {literal};",
            cancellationToken);

        await ExecuteAsync(connection, $"REVOKE CREATE ON SCHEMA public FROM {role};", cancellationToken);

        foreach (var (schema, rights) in RightsBySchema)
        {
            await ExecuteAsync(connection,
                $"""
                GRANT USAGE ON SCHEMA "{schema}" TO {role};
                GRANT {rights} ON ALL TABLES IN SCHEMA "{schema}" TO {role};
                GRANT USAGE, SELECT, UPDATE ON ALL SEQUENCES IN SCHEMA "{schema}" TO {role};
                ALTER DEFAULT PRIVILEGES IN SCHEMA "{schema}" GRANT {rights} ON TABLES TO {role};
                ALTER DEFAULT PRIVILEGES IN SCHEMA "{schema}" GRANT USAGE, SELECT, UPDATE ON SEQUENCES TO {role};
                """,
                cancellationToken);
        }

        foreach (var (schema, table, columns) in ColumnUpdates)
        {
            await ExecuteAsync(connection, $"GRANT UPDATE ({columns}) ON \"{schema}\".\"{table}\" TO {role};", cancellationToken);
        }
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
