using System.Net;
using System.Net.Http.Json;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Academics;

/// <summary>
/// The students of a section (EDP-33). Only active students of the section's class can be put in it, a section of another
/// school is not found, and a school without the Academic setup module is refused (SEC-AUTHZ-03, SEC-AUTHZ-04, SEC-AUTHZ-09).
/// </summary>
public class SectionRosterTests : TestBase
{
    private const string Domain = "roster.localhost";
    private const string OtherDomain = "other-roster.localhost";

    private sealed record RosterSetUp(EntityIds School, ClassOffering Offering, UserDetails Student, HttpSession Session);

    [Test]
    public async Task ShouldSetTheStudentsOfASectionAndReadThemBack()
    {
        var setUp = await SetUpAsync("Roster School", Domain, "admin@roster.local", enrolInClass: true);
        var sectionId = await AddSectionAsync(setUp);

        using var set = await setUp.Session.PutAsync($"/api/Sections/{sectionId}/students", new { studentIds = new[] { setUp.Student.PublicId } });
        set.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var read = await setUp.Session.GetAsync($"/api/Sections/{sectionId}/students");
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        var roster = await read.Content.ReadFromJsonAsync<List<RosterMember>>();
        roster.ShouldNotBeNull();
        roster.Count.ShouldBe(1);
        roster[0].StudentId.ShouldBe(setUp.Student.PublicId);
    }

    [Test]
    public async Task ShouldRefuseAStudentWhoIsNotActiveInTheSectionsClass()
    {
        var setUp = await SetUpAsync("Roster Not Enrolled", Domain, "admin@notenrolled.local", enrolInClass: false);
        var sectionId = await AddSectionAsync(setUp);

        using var response = await setUp.Session.PutAsync($"/api/Sections/{sectionId}/students", new { studentIds = new[] { setUp.Student.PublicId } });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldRemoveAStudentLeftOutOfTheRoster()
    {
        var setUp = await SetUpAsync("Roster Remove", Domain, "admin@remove-roster.local", enrolInClass: true);
        var sectionId = await AddSectionAsync(setUp);
        using var first = await setUp.Session.PutAsync($"/api/Sections/{sectionId}/students", new { studentIds = new[] { setUp.Student.PublicId } });
        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var empty = await setUp.Session.PutAsync($"/api/Sections/{sectionId}/students", new { studentIds = Array.Empty<Guid>() });

        empty.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var read = await setUp.Session.GetAsync($"/api/Sections/{sectionId}/students");
        (await read.Content.ReadFromJsonAsync<List<RosterMember>>())!.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldNotSetTheRosterOfAnotherSchoolsSection()
    {
        var first = await SetUpAsync("First Roster", Domain, "admin@first-roster.local", enrolInClass: true);
        var sectionId = await AddSectionAsync(first);
        var second = await SetUpAsync("Second Roster", OtherDomain, "admin@second-roster.local", enrolInClass: true);

        using var response = await second.Session.PutAsync($"/api/Sections/{sectionId}/students", new { studentIds = new[] { second.Student.PublicId } });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldRefuseTheRosterWhenTheAcademicSetupModuleIsOff()
    {
        // The module is switched off before the school exists, so no request has cached it as on.
        await SwitchModuleAsync(ModuleCode.AcademicSetup, active: false);
        var setUp = await SetUpAsync("Roster No Module", Domain, "admin@no-module-roster.local", enrolInClass: true);
        var campusId = await TestApp.MainCampusIdAsync(setUp.School.Id);
        var section = Section.Create(setUp.School.Id, campusId, setUp.Offering.Id, "Grade 7 - A");
        await TestApp.AddAsync(section);

        using var response = await setUp.Session.PutAsync($"/api/Sections/{section.PublicId}/students", new { studentIds = new[] { setUp.Student.PublicId } });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    /// <summary>Switches a catalogue module on or off for every school, as the master tenant does.</summary>
    private static async Task SwitchModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }

    private sealed record RosterMember(Guid StudentId, string StudentName);

    private static async Task<Guid> AddSectionAsync(RosterSetUp setUp)
    {
        using var created = await setUp.Session.PostAsync("/api/Sections", new { classOfferingId = setUp.Offering.PublicId, name = "Grade 5 - A" });
        created.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await created.Content.ReadFromJsonAsync<Guid>();
    }

    private static async Task<RosterSetUp> SetUpAsync(string name, string domain, string email, bool enrolInClass)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.AcademicSetup]);

        var student = UserDetails.Create(school.Id, "Zain", null, "Khan", UserType.Student, null);
        await TestApp.AddAsync(student);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        if (enrolInClass)
        {
            await TestApp.AddAsync(Enrolment.Create(school.Id, student.Id, offering.Id));
        }

        await TestApp.RunAsUserAsync(school.Id, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return new RosterSetUp(school, offering, student, session);
    }
}
