using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Web.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Communication;

/// <summary>Shared set-up for the broadcast list and delivery log tests (EDP-48).</summary>
internal static class CommunicationTestHelpers
{
    public const string SchoolDomain = "school1.localhost";
    public const string OtherSchoolDomain = "school2.localhost";
    public const string AdminEmail = "admin@school1.local";
    public const string OtherAdminEmail = "admin@school2.local";

    public static async Task<HttpSession> SignInToSchoolAsync(int schoolId, string domain, string email)
    {
        await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
        return session;
    }

    public static object Broadcast(string title, string? body, EventAudience audience) => new { title, body, audience };

    public static object ParentCommunicationModule(bool isActive) => new
    {
        name = "Parent communication",
        description = "Parent records, links to children and messages to parents.",
        isCore = false,
        isActive,
        sortOrder = 130,
    };

    /// <summary>Sends an all-school broadcast from the admin; the request must succeed.</summary>
    public static async Task SendAllAsync(HttpSession admin, string title)
    {
        using var sent = await admin.PostAsync("/api/Broadcasts", Broadcast(title, "Exams start on Monday.", EventAudience.All));
        sent.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, await sent.Content.ReadAsStringAsync());
    }

    /// <summary>Runs the dispatcher a minute ahead, so every queued message is due and the inbox message is sent.</summary>
    public static Task DispatchAsync(DateTimeOffset? now = null) =>
        OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, now ?? DateTimeOffset.UtcNow.AddMinutes(1), CancellationToken.None);

    public static async Task<JsonElement> GetJsonAsync(HttpSession session, string path)
    {
        using var response = await session.GetAsync(path);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, path);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    /// <summary>A school with the modules the delivery log needs (Students, Parent communication and Campus).</summary>
    public static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication, ModuleCode.Campus]);
        return school;
    }

    public static async Task<int> AddCampusAsync(int schoolId, string name, string code)
    {
        await TestApp.AddAsync(Campus.Create(schoolId, name, code));
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Name == name).Select(c => c.Id).SingleAsync();
    }

    public static async Task QueueAsync(int schoolId, int? campusId, string subject, string sourceKey)
    {
        TestApp.UseTenant(schoolId);
        await TestApp.AddAsync(OutboxMessage.Queue(schoolId, "campus-test-account", OutboxChannel.InApp, subject, "Body.", sourceKey, DateTimeOffset.UtcNow, campusId: campusId));
    }

    public static async Task<Guid> PublicIdAsync(int schoolId, int campusId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }

    /// <summary>Marks the school's message with this subject as a dead letter, the way the dispatcher does after its last attempt.</summary>
    public static async Task DeadLetterAsync(int schoolId, string subject, string error)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var message = await context.OutboxMessages.SingleAsync(m => m.Subject == subject);
        message.DeadLetter(error, DateTimeOffset.UtcNow);
        await context.SaveChangesAsync();
    }

    /// <summary>The public id of the school's message with this subject, as the API names it.</summary>
    public static async Task<Guid> MessagePublicIdAsync(int schoolId, string subject)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.OutboxMessages.Where(m => m.Subject == subject).Select(m => m.PublicId).SingleAsync();
    }
}
