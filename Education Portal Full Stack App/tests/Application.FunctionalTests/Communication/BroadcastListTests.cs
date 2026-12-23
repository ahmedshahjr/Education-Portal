using System.Net;
using System.Text.Json;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using static EducationPortal.Application.FunctionalTests.Communication.CommunicationTestHelpers;

namespace EducationPortal.Application.FunctionalTests.Communication;

/// <summary>
/// The list of past broadcasts (EDP-48): one row per broadcast, read from the outbox by its source key. It shows the audience,
/// the channels, the accounts reached, who sent it and how the messages went. Another school never sees a broadcast, and the
/// list is refused while the Parent communication module is off (AGENTS.md section 2).
/// </summary>
public class BroadcastListTests : TestBase
{
    [Test]
    public async Task ShouldListEachBroadcastWithItsAudienceChannelsRecipientsSenderAndDeliverySummary()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);

        // Nothing sent yet: the list is empty, not an error.
        (await GetJsonAsync(admin, "/api/Broadcasts")).GetArrayLength().ShouldBe(0);

        await SendAllAsync(admin, "Exam week");

        // Before the dispatcher runs: both messages are waiting.
        var queued = Single(await GetJsonAsync(admin, "/api/Broadcasts"));
        queued.GetProperty("title").GetString().ShouldBe("Exam week");
        queued.GetProperty("targetAudience").GetString().ShouldBe(nameof(EventAudience.All));
        queued.GetProperty("recipients").GetInt32().ShouldBe(1);
        queued.GetProperty("sentBy").GetString().ShouldBe(AdminEmail);
        queued.GetProperty("channels").EnumerateArray().Select(c => c.GetString()).ShouldBe(
            [nameof(OutboxChannel.InApp), nameof(OutboxChannel.Email)], ignoreOrder: true);
        queued.GetProperty("delivery").GetProperty("sent").GetInt32().ShouldBe(0);
        queued.GetProperty("delivery").GetProperty("pending").GetInt32().ShouldBe(2);
        queued.GetProperty("delivery").GetProperty("failed").GetInt32().ShouldBe(0);
        queued.GetProperty("id").GetGuid().ShouldNotBe(Guid.Empty);

        // The inbox message is delivered; the email has no SMTP host in tests, so it is retrying.
        await DispatchAsync();
        var sent = Single(await GetJsonAsync(admin, "/api/Broadcasts"));
        sent.GetProperty("id").GetGuid().ShouldBe(queued.GetProperty("id").GetGuid());
        sent.GetProperty("delivery").GetProperty("sent").GetInt32().ShouldBe(1);
        sent.GetProperty("delivery").GetProperty("pending").GetInt32().ShouldBe(1);
    }

    [Test]
    public async Task ShouldListNewestBroadcastsFirstAndNeverAnotherSchoolsBroadcasts()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        var other = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        using var otherAdmin = await SignInToSchoolAsync(other.Id, OtherSchoolDomain, OtherAdminEmail);

        await SendAllAsync(admin, "First");
        await SendAllAsync(admin, "Second");

        var titles = (await GetJsonAsync(admin, "/api/Broadcasts")).EnumerateArray()
            .Select(b => b.GetProperty("title").GetString()).ToList();
        titles.ShouldBe(["Second", "First"]);

        // The other school sees none of them, and its own list is empty.
        (await GetJsonAsync(otherAdmin, "/api/Broadcasts")).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefuseTheBroadcastListWhenTheParentCommunicationModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        using var master = TestHttp.CreateDevelopmentSession();
        (await master.SignInAsync(TestApp.AdministratorEmail, TestApp.AdministratorPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await master.PutAsync($"/api/Modules/{ModuleCode.ParentCommunication}", ParentCommunicationModule(isActive: false))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using (var refused = await admin.GetAsync("/api/Broadcasts"))
        {
            refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await refused.Content.ReadAsStringAsync()).ShouldContain("MODULE_NOT_ENABLED");
        }

        (await master.PutAsync($"/api/Modules/{ModuleCode.ParentCommunication}", ParentCommunicationModule(isActive: true))).Dispose();
        (await admin.GetAsync("/api/Broadcasts")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static JsonElement Single(JsonElement array)
    {
        array.GetArrayLength().ShouldBe(1);
        return array.EnumerateArray().Single();
    }
}
