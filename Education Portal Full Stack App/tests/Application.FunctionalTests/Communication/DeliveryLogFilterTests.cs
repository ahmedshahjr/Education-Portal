using System.Net;
using System.Text.Json;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using static EducationPortal.Application.FunctionalTests.Communication.CommunicationTestHelpers;

namespace EducationPortal.Application.FunctionalTests.Communication;

/// <summary>
/// The delivery log can be filtered by channel and by a day range (EDP-48), and each row shows the channel that carried a sent
/// message (DeliveredVia). Another school never sees the rows, a range that ends before it starts is refused, and the filters
/// are refused while the Parent communication module is off (AGENTS.md section 2). The campus filter is in
/// <see cref="DeliveryLogCampusFilterTests"/>.
/// </summary>
public class DeliveryLogFilterTests : TestBase
{
    [Test]
    public async Task ShouldFilterTheDeliveryLogByChannelAndShowTheChannelThatCarriedEachSentMessage()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        await SendAllAsync(admin, "Exam week");
        await DispatchAsync();

        var inApp = await GetJsonAsync(admin, $"/api/DeliveryLogs?channel={nameof(OutboxChannel.InApp)}");
        inApp.GetArrayLength().ShouldBe(1);
        var row = inApp.EnumerateArray().Single();
        row.GetProperty("channel").GetString().ShouldBe(nameof(OutboxChannel.InApp));
        // The inbox message was sent on its own channel, so DeliveredVia is that channel.
        row.GetProperty("deliveredVia").GetString().ShouldBe(nameof(OutboxChannel.InApp));

        var email = await GetJsonAsync(admin, $"/api/DeliveryLogs?channel={nameof(OutboxChannel.Email)}");
        email.GetArrayLength().ShouldBe(1);
        // The email is still retrying, so nothing carried it yet.
        email.EnumerateArray().Single().GetProperty("deliveredVia").ValueKind.ShouldBe(JsonValueKind.Null);

        (await GetJsonAsync(admin, $"/api/DeliveryLogs?channel={nameof(OutboxChannel.Sms)}")).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task ShouldFilterTheDeliveryLogByADayRangeWithBothEndsIncluded()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        await SendAllAsync(admin, "Exam week");

        // The messages were queued today (UTC), so the range is read against today.
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var tomorrow = today.AddDays(1);
        var yesterday = today.AddDays(-1);

        (await GetJsonAsync(admin, $"/api/DeliveryLogs?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}")).GetArrayLength().ShouldBe(2);
        (await GetJsonAsync(admin, $"/api/DeliveryLogs?from={yesterday:yyyy-MM-dd}&to={today:yyyy-MM-dd}")).GetArrayLength().ShouldBe(2);
        (await GetJsonAsync(admin, $"/api/DeliveryLogs?from={tomorrow:yyyy-MM-dd}")).GetArrayLength().ShouldBe(0);
        (await GetJsonAsync(admin, $"/api/DeliveryLogs?to={yesterday:yyyy-MM-dd}")).GetArrayLength().ShouldBe(0);
        (await GetJsonAsync(admin, $"/api/DeliveryLogs?from={today:yyyy-MM-dd}")).GetArrayLength().ShouldBe(2);
    }

    [Test]
    public async Task ShouldRefuseARangeThatEndsBeforeItStarts()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        using var refused = await admin.GetAsync($"/api/DeliveryLogs?from={today:yyyy-MM-dd}&to={today.AddDays(-1):yyyy-MM-dd}");
        refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldAcceptTheLatestDayTheRangeCanEndOn()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);

        // The last valid day (9999-12-30): the range works without overflowing the day after it.
        (await GetJsonAsync(admin, "/api/DeliveryLogs?to=9999-12-30")).GetArrayLength().ShouldBe(0);

        using var refused = await admin.GetAsync("/api/DeliveryLogs?to=9999-12-31");
        refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldNeverShowAnotherSchoolsMessagesThroughTheFilters()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        var other = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        using var otherAdmin = await SignInToSchoolAsync(other.Id, OtherSchoolDomain, OtherAdminEmail);
        await SendAllAsync(admin, "Only school one");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        (await GetJsonAsync(otherAdmin, $"/api/DeliveryLogs?channel={nameof(OutboxChannel.Email)}&from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}"))
            .GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefuseTheFilteredLogWhenTheParentCommunicationModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        using var master = TestHttp.CreateDevelopmentSession();
        (await master.SignInAsync(TestApp.AdministratorEmail, TestApp.AdministratorPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await master.PutAsync($"/api/Modules/{ModuleCode.ParentCommunication}", ParentCommunicationModule(isActive: false))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using (var refused = await admin.GetAsync($"/api/DeliveryLogs?channel={nameof(OutboxChannel.Email)}&from=2026-01-01"))
        {
            refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await refused.Content.ReadAsStringAsync()).ShouldContain("MODULE_NOT_ENABLED");
        }

        (await master.PutAsync($"/api/Modules/{ModuleCode.ParentCommunication}", ParentCommunicationModule(isActive: true))).Dispose();
    }
}
