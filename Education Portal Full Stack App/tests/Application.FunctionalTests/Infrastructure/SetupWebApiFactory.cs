using EducationPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EducationPortal.Application.FunctionalTests.Infrastructure;

/// <summary>
/// A host that gives test setup the owner's rights (row-level security does not apply to the owner, ADR-026). It does not
/// migrate or seed, and it acts as the same test user as the Development host, so the audit records of setup writes carry
/// the same actor as before. Requests of the application never go through it.
/// </summary>
public class SetupWebApiFactory(string ownerConnectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder
            .UseEnvironment("Production")
            .UseSetting("ConnectionStrings:EducationPortalDb", ownerConnectionString)
            .UseSetting("SubscriptionLifecycle:Enabled", "false");

        builder.ConfigureTestServices(services =>
        {
            services
                .RemoveAll<IUser>()
                .AddScoped<IUser, TestUser>();
        });
    }
}
