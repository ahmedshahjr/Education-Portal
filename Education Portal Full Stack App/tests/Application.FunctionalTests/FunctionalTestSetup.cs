using EducationPortal.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPortal.Application.FunctionalTests;

[SetUpFixture]
public class FunctionalTestSetup
{
    internal static IServiceScopeFactory ScopeFactory { get; private set; } = null!;
    internal static DatabaseResetter? DbResetter { get; private set; }
    internal static string ConnectionString { get; private set; } = string.Empty;
    internal static string RuntimeConnectionString { get; private set; } = string.Empty;
    internal static WebApiFactory DevelopmentFactory { get; private set; } = null!;
    internal static ProductionWebApiFactory ProductionFactory { get; private set; } = null!;

    /// <summary>
    /// Scopes for test setup and for the assertions that read the whole database: they connect as the owner, so the test
    /// can write rows of any school without a tenant. The application's own requests use <see cref="ScopeFactory"/> and the
    /// runtime role (SEC-CFG-04).
    /// </summary>
    internal static IServiceScopeFactory SetupScopeFactory { get; private set; } = null!;
    private static SetupWebApiFactory? _setupFactory;

    private static DistributedApplication? _app;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var cancellationToken = cts.Token;

        var builder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.TestAppHost>(
                args: [],
                configureBuilder: (options, _) =>
                {
                    options.DisableDashboard = true;
                });

        builder.Configuration["ASPIRE_ALLOW_UNSECURED_TRANSPORT"] = "true";

        _app = await builder
            .BuildAsync(cancellationToken)
            .WaitAsync(cancellationToken);

        await _app
            .StartAsync(cancellationToken)
            .WaitAsync(cancellationToken);

        await _app.ResourceNotifications.WaitForResourceHealthyAsync(
            Services.Database, cancellationToken);

        ConnectionString = (await _app.GetConnectionStringAsync(Services.Database))!;

        // The owner connection resets the database. The application's requests use the restricted runtime role, derived from
        // the owner connection and the test-only runtime password (SEC-CFG-04).
        RuntimeConnectionString = DatabaseConnections.DeriveRuntime(ConnectionString, WebApiFactory.RuntimePassword);

        // The Development host creates, provisions and seeds the schema first. The Production-mode host runs against it.
        DevelopmentFactory = new WebApiFactory(ConnectionString);
        ScopeFactory = DevelopmentFactory.Services.GetRequiredService<IServiceScopeFactory>();
        DbResetter = await DatabaseResetter.CreateAsync(ConnectionString);

        ProductionFactory = new ProductionWebApiFactory(RuntimeConnectionString);

        // The owner connection, with the test user: it does not migrate, it only gives test setup the owner's rights.
        _setupFactory = new SetupWebApiFactory(ConnectionString);
        SetupScopeFactory = _setupFactory.Services.GetRequiredService<IServiceScopeFactory>();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (DbResetter is not null) await DbResetter.DisposeAsync();
        if (_app is not null) await _app.DisposeAsync();
        if (ProductionFactory is not null) await ProductionFactory.DisposeAsync();
        if (_setupFactory is not null) await _setupFactory.DisposeAsync();
        if (DevelopmentFactory is not null) await DevelopmentFactory.DisposeAsync();
    }
}
