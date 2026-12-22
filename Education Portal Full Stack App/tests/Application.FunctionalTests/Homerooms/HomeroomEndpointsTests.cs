using System.Net;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Homerooms;

/// <summary>
/// The homeroom HTTP endpoints (EDP-63) refuse every request while the module that guards them is switched off (AGENTS.md section 2).
/// Assigning needs Academic setup; reading my sections needs Attendance. The handler tests cannot see this, because the module
/// check runs in the controller's request rules.
/// </summary>
public class HomeroomEndpointsTests : TestBase
{
    private const string Domain = "homeroom-http.localhost";
    private const string MineDomain = "homeroom-mine.localhost";
    private const string AdminEmail = "admin@homeroom-http.local";

    [Test]
    public async Task ShouldRefuseAssigningWhenTheAcademicSetupModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Homeroom HTTP School", Domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.AcademicSetup]);
        using var admin = await SignInToSchoolAsync(school.Id, Domain);
        using var master = TestHttp.CreateDevelopmentSession();
        (await master.SignInAsync(TestApp.AdministratorEmail, TestApp.AdministratorPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Positive control: the endpoint is reachable while the module is on.
        (await admin.PostAsync("/api/Homerooms", Assignment(Guid.NewGuid()))).StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);

        await SetModuleActiveAsync(master, ModuleCode.AcademicSetup, false);

        (await admin.PostAsync("/api/Homerooms", Assignment(Guid.NewGuid()))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task ShouldRefuseMySectionsWhenTheAttendanceModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Homeroom Mine School", MineDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Attendance]);
        using var admin = await SignInToSchoolAsync(school.Id, MineDomain);
        using var master = TestHttp.CreateDevelopmentSession();
        (await master.SignInAsync(TestApp.AdministratorEmail, TestApp.AdministratorPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Positive control: the list is reachable while the module is on.
        (await admin.GetAsync("/api/Homerooms/mine")).StatusCode.ShouldBe(HttpStatusCode.OK);

        await SetModuleActiveAsync(master, ModuleCode.Attendance, false);

        (await admin.GetAsync("/api/Homerooms/mine")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static object Assignment(Guid campus) => new { campusId = campus, classOfferingId = Guid.NewGuid(), section = "A", teacherId = Guid.NewGuid() };

    private static async Task SetModuleActiveAsync(HttpSession master, ModuleCode module, bool active)
    {
        (await master.PutAsync($"/api/Modules/{module}", new
        {
            name = module.ToString(),
            description = "Switched by the homeroom HTTP tests.",
            isCore = true,
            isActive = active,
            sortOrder = 30,
        })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private static async Task<HttpSession> SignInToSchoolAsync(int schoolId, string domain)
    {
        await TestApp.RunAsUserAsync(schoolId, AdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(AdminEmail, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }
}
