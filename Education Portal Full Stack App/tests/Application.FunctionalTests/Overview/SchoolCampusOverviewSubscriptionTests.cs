using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Schools;
using EducationPortal.Application.FunctionalTests.SchoolRequests;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Overview;

/// <summary>
/// The master's overview of schools carries each school's subscription status, or null when the school has none, so the
/// dashboard can draw the subscription donut from real data (EDP-85).
/// </summary>
public class SchoolCampusOverviewSubscriptionTests : TestBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    [Test]
    public async Task ShouldCarryEachSchoolsSubscriptionStatusAndNullWhenItHasNone()
    {
        var master = await SchoolRegistrationTests.SetUpPriceBookAsync();
        await TestApp.AddSchoolAsync("Unsubscribed Overview School", "unsubscribed-overview.localhost");
        await SchoolPlanTests.RegisterAsync();

        using var response = await master.GetAsync("/api/Overview/schools");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var schools = (await response.Content.ReadFromJsonAsync<List<OverviewSchool>>(Json))!;
        schools.Single(s => s.Name == "Plan School").SubscriptionStatus.ShouldBe(SubscriptionStatus.Trial);
        schools.Single(s => s.Name == "Unsubscribed Overview School").SubscriptionStatus.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRejectTheOverviewForAnAnonymousRequestOnASchoolDomain()
    {
        await SchoolRegistrationTests.SetUpPriceBookAsync();
        await TestApp.AddSchoolAsync("Overview Denied School", "overview-denied.localhost");

        using var response = await TestHttp.CreateDevelopmentSession("overview-denied.localhost").GetAsync("/api/Overview/schools");

        response.StatusCode.ShouldNotBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task ShouldShowASchoolWithOnlyACancelledSubscriptionAsCancelled()
    {
        var master = await SchoolRegistrationTests.SetUpPriceBookAsync();
        var school = await TestApp.AddSchoolAsync("Cancelled Overview School", "cancelled-overview.localhost");
        await TestApp.SubscribeAsync(school.Id, []);
        await CancelSubscriptionAsync(school.Id);

        using var response = await master.GetAsync("/api/Overview/schools");

        var schools = (await response.Content.ReadFromJsonAsync<List<OverviewSchool>>(Json))!;
        schools.Single(s => s.Name == "Cancelled Overview School").SubscriptionStatus.ShouldBe(SubscriptionStatus.Cancelled);
    }

    private static async Task CancelSubscriptionAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var subscription = await context.Subscriptions.SingleAsync(s => s.SchoolId == schoolId);
        context.Entry(subscription).Property(s => s.Status).CurrentValue = SubscriptionStatus.Cancelled;
        await context.SaveChangesAsync();
    }

    private sealed record OverviewSchool(string Name, SubscriptionStatus? SubscriptionStatus);
}
