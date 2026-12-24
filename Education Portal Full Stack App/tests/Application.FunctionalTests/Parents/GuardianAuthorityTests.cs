using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// A guardian's four authority flags for a student (EDP-31). Every active student keeps at least one guardian with legal
/// custody and one who receives financial notices. Another school's guardian is a 404 (SEC-AUTHZ-03), and the Students
/// module must be on (SEC-AUTHZ-04).
/// </summary>
public class GuardianAuthorityTests : TestBase
{
    private const string SchoolDomain = "guardians-one.localhost";

    [Test]
    public async Task ShouldSetTheFourAuthorityFlagsOfALinkedGuardian()
    {
        await TestApp.RunAsAdministratorAsync();
        var session = await SetUpSchoolAsync("Guardians Flags", SchoolDomain, "admin@guardians-flags.local");
        var parent = await AddPersonAsync(session, "Hina", "Parent");
        var student = await AddPersonAsync(session, "Zain", "Student");
        (await session.PostAsync($"/api/UserDetails/{parent}/children", new { studentId = student })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var response = await SetAuthorityAsync(session, parent, student, custody: true, pickup: true, academic: true, financial: true);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task ShouldRefuseRemovingTheLastGuardianWithLegalCustody()
    {
        await TestApp.RunAsAdministratorAsync();
        var session = await SetUpSchoolAsync("Guardians Custody", SchoolDomain, "admin@guardians-custody.local");
        var parent = await AddPersonAsync(session, "Hina", "Parent");
        var student = await AddPersonAsync(session, "Zain", "Student");
        (await session.PostAsync($"/api/UserDetails/{parent}/children", new { studentId = student })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SetAuthorityAsync(session, parent, student, custody: true, pickup: false, academic: false, financial: true)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var response = await SetAuthorityAsync(session, parent, student, custody: false, pickup: false, academic: false, financial: true);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldAllowRemovingCustodyWhenAnotherGuardianHoldsIt()
    {
        await TestApp.RunAsAdministratorAsync();
        var session = await SetUpSchoolAsync("Guardians Second", SchoolDomain, "admin@guardians-second.local");
        var mother = await AddPersonAsync(session, "Hina", "Parent");
        var father = await AddPersonAsync(session, "Bilal", "Parent");
        var student = await AddPersonAsync(session, "Zain", "Student");
        (await session.PostAsync($"/api/UserDetails/{mother}/children", new { studentId = student })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await session.PostAsync($"/api/UserDetails/{father}/children", new { studentId = student })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SetAuthorityAsync(session, mother, student, custody: true, pickup: false, academic: false, financial: true)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SetAuthorityAsync(session, father, student, custody: true, pickup: false, academic: false, financial: false)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var response = await SetAuthorityAsync(session, mother, student, custody: false, pickup: false, academic: false, financial: true);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task ShouldRefuseAGuardianWhoIsNotLinkedToTheStudent()
    {
        await TestApp.RunAsAdministratorAsync();
        var session = await SetUpSchoolAsync("Guardians Unlinked", SchoolDomain, "admin@guardians-unlinked.local");
        var parent = await AddPersonAsync(session, "Hina", "Parent");
        var student = await AddPersonAsync(session, "Zain", "Student");

        using var response = await SetAuthorityAsync(session, parent, student, custody: true, pickup: true, academic: true, financial: true);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldRefuseRemovingTheLastGuardianWhoReceivesFinancialNotices()
    {
        await TestApp.RunAsAdministratorAsync();
        var session = await SetUpSchoolAsync("Guardians Finance", SchoolDomain, "admin@guardians-finance.local");
        var parent = await AddPersonAsync(session, "Hina", "Parent");
        var student = await AddPersonAsync(session, "Zain", "Student");
        (await session.PostAsync($"/api/UserDetails/{parent}/children", new { studentId = student })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SetAuthorityAsync(session, parent, student, custody: true, pickup: false, academic: false, financial: true)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var response = await SetAuthorityAsync(session, parent, student, custody: true, pickup: false, academic: false, financial: false);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldReturnNotFoundForAGuardianIdThatDoesNotExist()
    {
        await TestApp.RunAsAdministratorAsync();
        var session = await SetUpSchoolAsync("Guardians Missing", SchoolDomain, "admin@guardians-missing.local");
        var student = await AddPersonAsync(session, "Zain", "Student");

        using var response = await SetAuthorityAsync(session, Guid.NewGuid(), student, custody: true, pickup: true, academic: true, financial: true);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldReturnNotFoundForAStudentOfAnotherSchool()
    {
        await TestApp.RunAsAdministratorAsync();
        var session = await SetUpSchoolAsync("Guardians Own", SchoolDomain, "admin@guardians-own.local");
        var parent = await AddPersonAsync(session, "Hina", "Parent");
        var otherSession = await SetUpSchoolAsync("Guardians Other", "guardians-other.localhost", "admin@guardians-other.local");
        var otherStudent = await AddPersonAsync(otherSession, "Zain", "Student");

        using var response = await SetAuthorityAsync(session, parent, otherStudent, custody: true, pickup: true, academic: true, financial: true);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static Task<HttpResponseMessage> SetAuthorityAsync(HttpSession session, Guid parent, Guid student, bool custody, bool pickup, bool academic, bool financial) =>
        session.PutAsync($"/api/UserDetails/{parent}/children/{student}/authority", new
        {
            hasLegalCustody = custody,
            canCollectStudent = pickup,
            receivesAcademicNotices = academic,
            receivesFinancialNotices = financial,
        });

    /// <summary>Adds a person of the given type and returns their public id.</summary>
    private static async Task<Guid> AddPersonAsync(HttpSession session, string firstName, string userType)
    {
        using var create = await session.PostAsync("/api/UserDetails", new { firstName, lastName = "Test", userType });
        create.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var response = await session.GetAsync("/api/UserDetails");
        var people = (await response.Content.ReadFromJsonAsync<List<PersonReadModel>>(Json))!;
        return people.Single(p => p.FirstName == firstName).Id;
    }

    // The master administrator is set up once per test, by the test itself, before its schools are added.
    private static async Task<HttpSession> SetUpSchoolAsync(string name, string domain, string email)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.RunAsUserAsync(school.Id, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private sealed record PersonReadModel(Guid Id, string FirstName, string? MiddleName, string LastName, UserType UserType, string? Phone);
}
