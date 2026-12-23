using EducationPortal.Shared;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddAzureContainerAppEnvironment("aca-env");

var database = builder
    .AddAzurePostgresFlexibleServer(Services.DatabaseServer)
    .WithPasswordAuthentication()
    .RunAsContainer(container => container
        .WithLifetime(ContainerLifetime.Persistent)
        .WithHostPort(LocalPorts.DatabaseServer))
    .AddDatabase(Services.Database);

var web = builder.AddDotnetProject(Services.WebApi, "../Web/Web.csproj")
    // The owner connection is injected under its own name. The application connects as the restricted runtime role,
    // which it derives from this connection and a password, so requests never run as the owner (SEC-CFG-04, ADR-026).
    .WithReference(database, connectionName: Services.DatabaseMigrationsConnection)
    .WaitFor(database)
    .WithExternalHttpEndpoints()
    .WithAspNetCoreEnvironment()
    .WithUrlForEndpoint("http", url =>
    {
        url.DisplayText = "Scalar API Reference";
        url.Url = "/scalar";
    });

if (builder.ExecutionContext.IsRunMode)
{
    // Password of the restricted runtime role. Generated once and kept in the AppHost's user-secrets, never in the
    // repository (SEC-SECRET-04). The application sets the role's password from it on every start (DatabaseRoles).
    var runtimePassword = builder.AddParameter(
        Services.DatabaseRuntimePassword,
        new GenerateParameterDefault { MinLength = 32, Special = false },
        secret: true,
        persist: true);

    web.WithEnvironment("Database__RuntimePassword", runtimePassword);

    // Local secret store: HashiCorp Vault in dev mode, which serves KV version 2 at "secret/" (ADR-006). Dev mode keeps
    // data in memory, so run scripts/vault-seed after a new container starts. The root token is generated once and
    // kept in the AppHost's user-secrets, never in the repository (SEC-SECRET-01, SEC-SECRET-04). Deployed
    // environments use the cloud store set by Secrets:Provider instead.
    var vaultToken = builder.AddParameter(
        Services.VaultDevToken,
        new GenerateParameterDefault { MinLength = 32, Special = false },
        secret: true,
        persist: true);

    var vault = builder.AddContainer(Services.Vault, "hashicorp/vault", "2.2.1")
        .WithLifetime(ContainerLifetime.Persistent)
        .WithHttpEndpoint(port: LocalPorts.Vault, targetPort: 8200, name: "http")
        .WithEnvironment("VAULT_DEV_ROOT_TOKEN_ID", vaultToken)
        .WithEnvironment("VAULT_DEV_LISTEN_ADDRESS", "0.0.0.0:8200")
        .WithHttpHealthCheck("/v1/sys/health");

    web.WithEnvironment("Secrets__Provider", "HashiCorp")
        .WithEnvironment("Secrets__HashiCorp__Address", vault.GetEndpoint("http"))
        .WithEnvironment("Secrets__HashiCorp__AuthMethod", "Token")
        .WithEnvironment("Secrets__HashiCorp__Token", vaultToken)
        .WaitFor(vault);

    // Local virus scanner for homework files (EDP-61): ClamAV runs as a container and the API scans every upload over
    // its TCP port before the file is kept. No WaitFor: the API starts without it, and an upload is refused while the
    // scanner is unavailable (fail closed). The first start downloads the virus signatures and takes a few minutes.
    var clamAv = builder.AddContainer(Services.ClamAv, "clamav/clamav", "1.4")
        .WithLifetime(ContainerLifetime.Persistent)
        .WithEndpoint(port: LocalPorts.ClamAv, targetPort: 3310, name: "clamav", scheme: "tcp");

    web.WithEnvironment("Scanning__ClamAv__Host", "localhost")
        .WithEnvironment("Scanning__ClamAv__Port", LocalPorts.ClamAv.ToString());

    // Local observability stack (ADR-007): the app sends logs, metrics and traces to the Collector only, which
    // forwards them to Prometheus, Loki, Jaeger and the Aspire dashboard. Grafana shows all three.
    var otelCollector = builder.AddObservabilityStack();

    // No WaitFor: the app must start and run even when the Collector is down; export retries in the background.
    web.WithEnvironment("Observability__OtlpEndpoint", otelCollector.GetEndpoint("grpc"));

    builder.AddJavaScriptApp(Services.WebFrontend, "./../Web/ClientApp")
        .WithRunScript("start")
        .WithReference(web)
        .WaitFor(web)
        .WithHttpEndpoint(port: LocalPorts.WebFrontend, env: "PORT")
        .WithExternalHttpEndpoints();
}

builder.Build().Run();
