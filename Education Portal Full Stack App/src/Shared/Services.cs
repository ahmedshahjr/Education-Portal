namespace EducationPortal.Shared;

public static class Services
{
    /// <summary>
    /// The name of the Web Frontend service.
    /// This service is responsible for hosting the frontend application.
    /// </summary>
    public const string WebFrontend = "webfrontend";

    /// <summary>
    /// The name of the Web API service.
    /// This service is responsible for hosting the Web API application.
    /// </summary>
    public const string WebApi = "webapi";

    /// <summary>
    /// The name of the Database Server service.
    /// This service is responsible for hosting the PostgreSQL database server.
    /// </summary>
    public const string DatabaseServer = "dbserver";

    /// <summary>
    /// The name of the Database.
    /// This is the name of the database that will be created and used by the application.
    /// </summary>
    public const string Database = "EducationPortalDb";

    /// <summary>
    /// The connection name of the database owner (migrations, role provisioning, development seed). The application's own
    /// requests never use it: they connect as the restricted runtime role (SEC-CFG-04, ADR-026).
    /// </summary>
    public const string DatabaseMigrationsConnection = "EducationPortalMigrations";

    /// <summary>The Aspire parameter that holds the password of the restricted runtime role (development only).</summary>
    public const string DatabaseRuntimePassword = "database-runtime-password";

    /// <summary>
    /// The name of the local HashiCorp Vault container (development only).
    /// It is the secret store behind ISecretProvider when running locally (ADR-006).
    /// </summary>
    public const string Vault = "vault";

    /// <summary>The local ClamAV virus scanner for homework files (development only). The API scans uploads with it (EDP-61).</summary>
    public const string ClamAv = "clamav";

    /// <summary>The name of the Aspire parameter that holds the local Vault's root token (development only).</summary>
    public const string VaultDevToken = "vault-dev-token";

    /// <summary>The local OpenTelemetry Collector (development only). The app sends all telemetry here (ADR-007).</summary>
    public const string OtelCollector = "otel-collector";

    /// <summary>The local Prometheus that stores metrics (development only).</summary>
    public const string Prometheus = "prometheus";

    /// <summary>The local Loki that stores logs (development only).</summary>
    public const string Loki = "loki";

    /// <summary>The local Jaeger that stores traces (development only).</summary>
    public const string Jaeger = "jaeger";

    /// <summary>The local Grafana that shows metrics, logs and traces (development only).</summary>
    public const string Grafana = "grafana";
}
