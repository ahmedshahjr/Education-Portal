using EducationPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using EducationPortal.Infrastructure.Data;

namespace EducationPortal.Application.FunctionalTests.Infrastructure;

/// <summary>
/// The Development host. It creates and seeds the schema when it starts, so it runs first. Its sign-in limit is raised,
/// because every test signs in from the same address; <see cref="Hosting.SignInRateLimitTests"/> checks the real limit.
/// </summary>
public class WebApiFactory(string ownerConnectionString) : WebApplicationFactory<Program>
{
    /// <summary>
    /// The password of the restricted runtime role in the test database. It is a test-only value: the database is a
    /// throw-away container, and the Development host sets the role's password from it on every start.
    /// </summary>
    internal const string RuntimePassword = "functional-test-only-runtime-7c2e9d4b1f6a";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder
            // The owner runs the migrations and the seed; the requests of the host run as the restricted runtime role.
            .UseSetting("ConnectionStrings:EducationPortalMigrations", ownerConnectionString)
            .UseSetting(DatabaseConnections.RuntimePasswordKey, RuntimePassword)
            .UseSetting("RateLimiting:SignInPermitLimit", "1000")
            .UseSetting("RateLimiting:SchoolRequestPermitLimit", "1000")
            // Tests run the lifecycle by hand at a chosen time (SubscriptionLifecycleTests), never on the clock.
            .UseSetting("SubscriptionLifecycle:Enabled", "false")
            // Tests dispatch the outbox by calling OutboxDispatchJob.RunAsMasterAsync at a chosen time, never on the clock.
            .UseSetting("OutboxDispatch:Enabled", "false")
            // Tests sweep the late fines by calling FeeLateFineJob.RunAsMasterAsync at a chosen time, never on the clock.
            .UseSetting("FeeLateFines:Enabled", "false");

        builder.ConfigureTestServices(services =>
        {
            services
                .RemoveAll<IUser>()
                .AddScoped<IUser, TestUser>()
                .RemoveAll<ISecretProvider>()
                .AddSingleton<ISecretProvider, Security.FakeSecretStore>()
                // The WhatsApp and SMS senders never leave the test host; each test sets the outcome it needs (MessagingChannelFake).
                .RemoveAll<IWhatsAppSender>()
                .AddSingleton<IWhatsAppSender, MessagingChannelFake>()
                .RemoveAll<ISmsSender>()
                .AddSingleton<ISmsSender, MessagingChannelFake>()
                // Homework files are scanned by a fake that never leaves the test host (HomeworkFileScannerFake).
                .RemoveAll<EducationPortal.Application.Common.Interfaces.IHomeworkFileScanner>()
                .AddSingleton<EducationPortal.Application.Common.Interfaces.IHomeworkFileScanner, HomeworkFileScannerFake>()
                .RemoveAll<ITenantSecretProvider>()
                .AddScoped<ITenantSecretProvider, Security.FakeTenantSecretStore>()
                // A test-only use case of the paid Fees module, so the module refusal can be checked end to end (ModuleDenialTests).
                .AddTransient<Modules.FeesModuleProbeHandler>();
        });
    }
}
