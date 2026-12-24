using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Web.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPortal.Application.FunctionalTests.Communication;

/// <summary>
/// Broadcasts are queued in the outbox and sent by the dispatcher (T-011.1). A failed send is retried with backoff and, after
/// the last attempt, becomes a dead letter that an administrator can retry. Another school never sees or retries a message,
/// and every request is refused while the Parent communication module is off (AGENTS.md section 2).
/// </summary>
public class OutboxTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string OtherSchoolDomain = "school2.localhost";
    private const string AdminEmail = "admin@school1.local";
    private const string OtherAdminEmail = "admin@school2.local";

    [Test]
    public async Task ShouldQueueABroadcastRetryItWithBackoffAndDeadLetterAfterTheLastAttempt()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        // The first run is a minute after the broadcast, so the message is due and the later backoffs are measured from it.
        var firstRun = DateTimeOffset.UtcNow.AddMinutes(1);

        using var sent = await admin.PostAsync("/api/Broadcasts", Broadcast("Exam week", "Exams start on Monday.", EventAudience.All));
        sent.StatusCode.ShouldBe(HttpStatusCode.OK, await sent.Content.ReadAsStringAsync());
        (await sent.Content.ReadFromJsonAsync<int>()).ShouldBe(1);

        // One inbox message and one email for the admin, who has an address.
        var queued = await ReadLogAsync(admin, null);
        queued.GetArrayLength().ShouldBe(2);
        Channel(queued, nameof(OutboxChannel.Email)).GetProperty("status").GetString().ShouldBe(nameof(OutboxStatus.Queued));
        Channel(queued, nameof(OutboxChannel.InApp)).GetProperty("status").GetString().ShouldBe(nameof(OutboxStatus.Queued));
        Channel(queued, nameof(OutboxChannel.Email)).GetProperty("subject").GetString().ShouldBe("Exam week");

        // No SMTP host is configured in tests, so every email attempt fails closed and is recorded with the error type only.
        // The inbox message is delivered at once.
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, firstRun, CancellationToken.None);
        var afterFirst = await ReadLogAsync(admin, null);
        Channel(afterFirst, nameof(OutboxChannel.InApp)).GetProperty("status").GetString().ShouldBe(nameof(OutboxStatus.Sent));
        var retrying = Channel(afterFirst, nameof(OutboxChannel.Email));
        retrying.GetProperty("status").GetString().ShouldBe(nameof(OutboxStatus.Retrying));
        retrying.GetProperty("attempts").GetInt32().ShouldBe(1);
        retrying.GetProperty("lastError").GetString().ShouldBe(nameof(InvalidOperationException));

        (await ReadNotificationTitlesAsync(admin)).ShouldContain("Exam week");

        // Before the backoff ends nothing is attempted again.
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, firstRun.AddSeconds(30), CancellationToken.None);
        Channel(await ReadLogAsync(admin, null), nameof(OutboxChannel.Email)).GetProperty("attempts").GetInt32().ShouldBe(1);

        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, firstRun.AddMinutes(3), CancellationToken.None);
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, firstRun.AddMinutes(10), CancellationToken.None);

        var dead = Single(await ReadLogAsync(admin, nameof(OutboxStatus.DeadLetter)));
        dead.GetProperty("channel").GetString().ShouldBe(nameof(OutboxChannel.Email));
        dead.GetProperty("attempts").GetInt32().ShouldBe(EducationPortal.Domain.Entities.OutboxMessage.MaxAttempts);
        var id = dead.GetProperty("id").GetGuid();

        (await admin.PostAsync($"/api/DeliveryLogs/{id}/retry", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var requeued = Single(await ReadLogAsync(admin, nameof(OutboxStatus.Queued)));
        requeued.GetProperty("attempts").GetInt32().ShouldBe(0);

        // A message that is not a dead letter cannot be retried.
        (await admin.PostAsync($"/api/DeliveryLogs/{id}/retry", new { })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldAddTheSchoolsLocalizedFooterToEveryBroadcastBody()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);

        // The school has no country, so the footer is the English one.
        using var sent = await admin.PostAsync("/api/Broadcasts", Broadcast("Exam week", "Exams start on Monday.", EventAudience.All));
        sent.StatusCode.ShouldBe(HttpStatusCode.OK, await sent.Content.ReadAsStringAsync());
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, DateTimeOffset.UtcNow.AddMinutes(1), CancellationToken.None);

        using var response = await admin.GetAsync("/api/Notifications");
        var items = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("items");
        items.EnumerateArray().Single(i => i.GetProperty("title").GetString() == "Exam week")
            .GetProperty("body").GetString()
            .ShouldBe("Exams start on Monday.\n\nSent by your school through the Education Portal.");
    }

    [Test]
    public async Task ShouldNeverLetAnotherSchoolReadOrRetryTheDeliveryLog()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        var other = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        using var otherAdmin = await SignInToSchoolAsync(other.Id, OtherSchoolDomain, OtherAdminEmail);

        (await admin.PostAsync("/api/Broadcasts", Broadcast("Only school one", null, EventAudience.All))).StatusCode.ShouldBe(HttpStatusCode.OK);
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, DateTimeOffset.UtcNow.AddHours(1), CancellationToken.None);
        var id = Channel(await ReadLogAsync(admin, null), nameof(OutboxChannel.Email)).GetProperty("id").GetGuid();

        (await ReadLogAsync(otherAdmin, null)).GetArrayLength().ShouldBe(0);
        (await otherAdmin.PostAsync($"/api/DeliveryLogs/{id}/retry", new { })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldRefuseEveryRequestWhenTheParentCommunicationModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        using var master = TestHttp.CreateDevelopmentSession();
        (await master.SignInAsync(TestApp.AdministratorEmail, TestApp.AdministratorPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);

        using (var off = await master.PutAsync($"/api/Modules/{ModuleCode.ParentCommunication}", ParentCommunicationModule(isActive: false)))
        {
            off.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var refused = await admin.PostAsync("/api/Broadcasts", Broadcast("Off", null, EventAudience.All)))
        {
            refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await refused.Content.ReadAsStringAsync()).ShouldContain("MODULE_NOT_ENABLED");
        }

        using (var refused = await admin.GetAsync("/api/DeliveryLogs"))
        {
            refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await refused.Content.ReadAsStringAsync()).ShouldContain("MODULE_NOT_ENABLED");
        }

        (await master.PutAsync($"/api/Modules/{ModuleCode.ParentCommunication}", ParentCommunicationModule(isActive: true))).Dispose();
        (await admin.GetAsync("/api/DeliveryLogs")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task ShouldEmailTheRenewalReminderOnceToTheSchoolsAdministrators()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        var now = DateTimeOffset.UtcNow;

        // A monthly period that ends in 7 days, so the lifecycle job queues the 7-day reminder. The period starts a calendar month
        // before its end, counted back from the end: counted forward from today, a month of different length can end 8 days out.
        var periodEnd = now.AddDays(7);
        var subscription = await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication], periodEnd.AddMonths(-1));
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);

        await SubscriptionLifecycleJob.RunAsMasterAsync(FunctionalTestSetup.SetupScopeFactory, now, CancellationToken.None);
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, now, CancellationToken.None);

        // The administrator gets one inbox message and one email for the reminder.
        var reminders = (await ReadLogAsync(admin, null)).EnumerateArray()
            .Where(l => l.GetProperty("subject").GetString() == "Your subscription period ends soon").ToList();
        reminders.Count.ShouldBe(2);
        reminders.Single(l => l.GetProperty("channel").GetString() == nameof(OutboxChannel.Email)).GetProperty("status").GetString()
            .ShouldBe(nameof(OutboxStatus.Retrying));
        reminders.Single(l => l.GetProperty("channel").GetString() == nameof(OutboxChannel.InApp)).GetProperty("status").GetString()
            .ShouldBe(nameof(OutboxStatus.Sent));

        // Running again sends nothing new: the reminder is marked sent and its messages are already queued.
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, now.AddMinutes(1), CancellationToken.None);
        (await ReadLogAsync(admin, null)).EnumerateArray()
            .Count(l => l.GetProperty("subject").GetString() == "Your subscription period ends soon").ShouldBe(2);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var reminder = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().RenewalReminders.AsNoTracking()
            .SingleAsync(r => r.SubscriptionId == subscription.Id && r.DaysBefore == 7);
        reminder.SentAt.ShouldNotBeNull();
    }

    private static object ParentCommunicationModule(bool isActive) => new
    {
        name = "Parent communication",
        description = "Parent records, links to children and messages to parents.",
        isCore = false,
        isActive,
        sortOrder = 130,
    };

    private static object Broadcast(string title, string? body, EventAudience audience) => new { title, body, audience };

    private static JsonElement Channel(JsonElement array, string channel) =>
        array.EnumerateArray().Single(m => m.GetProperty("channel").GetString() == channel);

    private static async Task<List<string>> ReadNotificationTitlesAsync(HttpSession session)
    {
        using var response = await session.GetAsync("/api/Notifications");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var items = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("items");
        return items.EnumerateArray().Select(i => i.GetProperty("title").GetString()!).ToList();
    }

    private static JsonElement Single(JsonElement array)
    {
        array.GetArrayLength().ShouldBe(1);
        return array.EnumerateArray().Single();
    }

    private static async Task<JsonElement> ReadLogAsync(HttpSession session, string? status)
    {
        var path = status is null ? "/api/DeliveryLogs" : $"/api/DeliveryLogs?status={status}";
        using var response = await session.GetAsync(path);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, path);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    private static async Task<HttpSession> SignInToSchoolAsync(int schoolId, string domain, string email)
    {
        await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }

    [Test]
    public async Task ShouldCountTheRecipientsOfABroadcastWithoutQueueingAnything()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);

        using var count = await admin.GetAsync("/api/Broadcasts/recipient-count?audience=All");
        count.StatusCode.ShouldBe(HttpStatusCode.OK, await count.Content.ReadAsStringAsync());
        (await count.Content.ReadFromJsonAsync<int>()).ShouldBe(1);

        // The preview queues nothing: the delivery log stays empty.
        (await ReadLogAsync(admin, null)).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefuseTheRecipientCountWhenTheParentCommunicationModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);

        using var count = await admin.GetAsync("/api/Broadcasts/recipient-count?audience=All");
        count.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
