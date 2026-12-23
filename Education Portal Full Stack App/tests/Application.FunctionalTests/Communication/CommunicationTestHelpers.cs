using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Jobs;
using Microsoft.Extensions.DependencyInjection;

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
}
