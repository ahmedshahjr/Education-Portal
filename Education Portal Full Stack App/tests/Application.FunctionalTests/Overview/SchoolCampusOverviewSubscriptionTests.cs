using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Schools;
using EducationPortal.Application.FunctionalTests.SchoolRequests;
using EducationPortal.Domain.Enums;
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

    private sealed record OverviewSchool(string Name, SubscriptionStatus? SubscriptionStatus);
}
