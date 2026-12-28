using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.StudentAdmissions.Dtos;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentAdmissions;

/// <summary>
/// An admission form may carry the identity document the school's country pack asks for (EDP-27). The number must have
/// that document's format, a document the pack does not use or whose format is not confirmed is refused, and the number is
/// stored encrypted (EDP-4), never in clear.
/// </summary>
public class CreateStudentAdmissionIdentityTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string SchoolAdminEmail = "admin@school1.local";

    [Test]
    public async Task ShouldRevealTheFullCnicToAnAdministratorOnRequest()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");
        using var created = await session.PostAsync("/api/StudentAdmissions", Admission(IdentityDocumentType.Cnic, "35202-1234567-1"));
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var id = await created.Content.ReadFromJsonAsync<Guid>();

        using var revealed = await session.PostAsync($"/api/StudentAdmissions/{id}/identity-number/unmask", new { });

        revealed.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await revealed.Content.ReadFromJsonAsync<string>()).ShouldBe("35202-1234567-1");
    }

    [Test]
    public async Task ShouldShowOnlyTheLastFourCharactersOfTheCnicOnTheAdmissionRead()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");
        using var created = await session.PostAsync("/api/StudentAdmissions", Admission(IdentityDocumentType.Cnic, "35202-1234567-1"));
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var id = await created.Content.ReadFromJsonAsync<Guid>();

        using var get = await session.GetAsync($"/api/StudentAdmissions/{id}");
        get.StatusCode.ShouldBe(HttpStatusCode.OK);
        var read = await get.Content.ReadFromJsonAsync<StudentAdmissionDto>(new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } });

        read.ShouldNotBeNull();
        read.IdentityNumberMasked.ShouldBe("***********67-1");
        read.IdentityNumberMasked!.ShouldNotContain("35202");
    }

    [Test]
    public async Task ShouldStoreAPakistaniCnicEncrypted()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");

        using var response = await session.PostAsync("/api/StudentAdmissions", Admission(IdentityDocumentType.Cnic, "35202-1234567-1"));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var stored = await ReadIdentityAsync();
        stored.Document.ShouldBe(IdentityDocumentType.Cnic);
        stored.Cipher.ShouldNotBeNullOrWhiteSpace();
        stored.Cipher.ShouldNotContain("35202-1234567-1");
        (await DecryptAsync(stored.Cipher)).ShouldBe("35202-1234567-1");
    }

    [Test]
    public async Task ShouldRefuseANumberThatIsNotInTheDocumentsFormat()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");

        using var response = await session.PostAsync("/api/StudentAdmissions", Admission(IdentityDocumentType.Cnic, "3520212345671"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadIdentityAsync()).Document.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseADocumentThatTheSchoolsCountryDoesNotUse()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");

        using var response = await session.PostAsync("/api/StudentAdmissions", Admission(IdentityDocumentType.SaudiNationalId, "1234567890"));

        // A foreign field is a forbidden write, not a wrong value (REGION_FEATURE_NOT_ENABLED).
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadIdentityAsync()).Document.ShouldBeNull();
    }

    [Test]
    public async Task ShouldStoreAnEmiratesIdInItsConfirmedFormat()
    {
        using var session = await SignInSchoolAsync("AE", "United Arab Emirates");

        using var response = await session.PostAsync("/api/StudentAdmissions", Admission(IdentityDocumentType.EmiratesId, "784-1990-1234567-1"));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var stored = await ReadIdentityAsync();
        stored.Document.ShouldBe(IdentityDocumentType.EmiratesId);
        (await DecryptAsync(stored.Cipher!)).ShouldBe("784-1990-1234567-1");
    }

    [Test]
    public async Task ShouldRefuseAnUaeIqamaWhileItsFormatIsNotConfirmed()
    {
        using var session = await SignInSchoolAsync("AE", "United Arab Emirates");

        using var response = await session.PostAsync("/api/StudentAdmissions", Admission(IdentityDocumentType.UaeIqama, "1234567890"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadIdentityAsync()).Document.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseADocumentWithoutItsNumber()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");

        using var response = await session.PostAsync("/api/StudentAdmissions", Admission(IdentityDocumentType.Cnic, null));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private async Task<HttpSession> SignInSchoolAsync(string countryCode, string countryName)
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        var country = await TestApp.AddCountryAsync(countryCode, countryName, ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        using var assign = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = country.PublicId });
        assign.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await TestApp.RunAsUserAsync(school.Id, SchoolAdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(SchoolDomain);
        using var signIn = await session.SignInAsync(SchoolAdminEmail, TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }

    private static object Admission(IdentityDocumentType document, string? number) => new
    {
        firstName = "Ali",
        lastName = "Khan",
        dateOfBirth = "2014-05-01",
        gender = "Male",
        fatherName = "Usman Khan",
        nationality = "Pakistani",
        address = "House 1, Street 2",
        city = "Lahore",
        classApplied = "Class 5",
        guardianPhone = "+923001234567",
        admissionDate = "2026-01-15",
        identityDocument = document.ToString(),
        identityNumber = number,
    };

    /// <summary>Reads the stored identity fields in the school's own scope, as the tenant filter requires.</summary>
    private async Task<(IdentityDocumentType? Document, string? Cipher)> ReadIdentityAsync()
    {
        var school = await TestApp.FindSchoolIdAsync(SchoolDomain);
        using var scope = SchoolScope(school!.Id);
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var profile = await context.StudentProfiles.AsNoTracking().SingleOrDefaultAsync();
        return profile is null ? (null, null) : (profile.IdentityDocument, profile.IdentityNumberEncrypted);
    }

    private static IServiceScope SchoolScope(int schoolId)
    {
        var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        return scope;
    }

    private async Task<string> DecryptAsync(string cipher)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var encryptor = scope.ServiceProvider.GetRequiredService<IFieldEncryptor>();
        return await encryptor.DecryptAsync(cipher, nameof(StudentProfile), "identity", CancellationToken.None);
    }
}
