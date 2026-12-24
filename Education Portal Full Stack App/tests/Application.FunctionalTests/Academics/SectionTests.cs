using System.Net;
using System.Net.Http.Json;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Academics;

/// <summary>
/// Sections of a class offering and the teachers assigned to them. A section is on its offering's campus, a teacher must be a
/// teacher of the same school, and another school's offering is not found (SEC-AUTHZ-03, SEC-AUTHZ-04).
/// </summary>
public class SectionTests : TestBase
{
    private const string Domain = "sections.localhost";
    private const string OtherDomain = "other-sections.localhost";

    private sealed record SectionSetUp(EntityIds School, ClassOffering Offering, UserDetails Teacher, HttpSession Session);

    [Test]
    public async Task ShouldAddASectionToAClassOfferingAndAssignATeacher()
    {
        var setUp = await SetUpAsync("Sections School", Domain, "admin@sections.local");

        using var created = await setUp.Session.PostAsync("/api/Sections", new { classOfferingId = setUp.Offering.PublicId, name = "Grade 5 - A" });
        created.StatusCode.ShouldBe(HttpStatusCode.OK);
        var sectionId = (await created.Content.ReadFromJsonAsync<Guid>());

        using var assigned = await setUp.Session.PostAsync("/api/Sections/teachers", new { sectionId, teacherId = setUp.Teacher.PublicId });
        assigned.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task ShouldNotFindTheClassOfferingOfAnotherSchool()
    {
        var first = await SetUpAsync("First Sections", Domain, "admin@first-sections.local");
        var second = await SetUpAsync("Second Sections", OtherDomain, "admin@second-sections.local");

        using var response = await second.Session.PostAsync("/api/Sections", new { classOfferingId = first.Offering.PublicId, name = "Grade 5 - B" });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldRefuseAnAssignmentOfSomeoneWhoIsNotATeacher()
    {
        var setUp = await SetUpAsync("Not Teacher School", Domain, "admin@notteacher.local");
        var student = UserDetails.Create(setUp.School.Id, "Zain", null, "Khan", UserType.Student, null);
        await TestApp.AddAsync(student);
        using var created = await setUp.Session.PostAsync("/api/Sections", new { classOfferingId = setUp.Offering.PublicId, name = "Grade 6 - A" });
        var sectionId = await created.Content.ReadFromJsonAsync<Guid>();

        using var response = await setUp.Session.PostAsync("/api/Sections/teachers", new { sectionId, teacherId = student.PublicId });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private static async Task<SectionSetUp> SetUpAsync(string name, string domain, string email)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.AcademicSetup]);

        var teacher = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);

        await TestApp.RunAsUserAsync(school.Id, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return new SectionSetUp(school, offering, teacher, session);
    }
}
