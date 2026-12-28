using System.Net.Http.Json;
using System.Net;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Security;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Users;

/// <summary>
/// A person of the school may carry the identity document the school's country pack asks for (EDP-27). The number is
/// checked the same way as at admission, stored encrypted (EDP-4), and an update that does not send it keeps it.
/// </summary>
public class UserDetailsIdentityTests : TestBase
{
    private const string SchoolDomain = "staff-identity.localhost";
    private const string SchoolAdminEmail = "admin@staff-identity.local";

    [Test]
    public async Task ShouldStoreAPersonsCnicEncrypted()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");

        using var response = await session.PostAsync("/api/UserDetails", Person(IdentityDocumentType.Cnic, "35202-1234567-1"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stored = await ReadIdentityAsync(await ReadPersonIdAsync(response));
        stored.Document.ShouldBe(IdentityDocumentType.Cnic);
        stored.Cipher.ShouldNotBeNull();
        stored.Cipher.ShouldNotContain("35202-1234567-1");
        (await DecryptAsync(stored.Cipher)).ShouldBe("35202-1234567-1");
    }

    [Test]
    public async Task ShouldStoreTheMaskedNumberBesideTheEncryptedOne()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");

        using var response = await session.PostAsync("/api/UserDetails", Person(IdentityDocumentType.Cnic, "35202-1234567-1"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stored = await ReadIdentityAsync(await ReadPersonIdAsync(response));
        stored.Masked.ShouldBe(new string('*', 11) + "67-1");
    }

    [Test]
    public async Task ShouldListAPersonsNumberMaskedAndNeverInFull()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");
        using var created = await session.PostAsync("/api/UserDetails", Person(IdentityDocumentType.Cnic, "35202-1234567-1"));
        created.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var response = await session.GetAsync("/api/UserDetails");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain(new string('*', 11) + "67-1");
        body.ShouldNotContain("35202-1234567-1");
    }

    [Test]
    public async Task ShouldAnswer503AndSaveNobodyWhenNoSecretStoreIsConfigured()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");
        FakeSecretStore.IsConfigured = false;
        try
        {
            using var response = await session.PostAsync("/api/UserDetails", Person(IdentityDocumentType.Cnic, "35202-1234567-1", "Unsaved"));

            response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
            var body = await response.Content.ReadAsStringAsync();
            body.ShouldContain(ServiceUnavailableException.ErrorCode);
            // The setting to check is in the log only (SEC-WEB-06).
            body.ShouldNotContain("Secrets:Provider");
        }
        finally
        {
            FakeSecretStore.IsConfigured = true;
        }

        using var list = await session.GetAsync("/api/UserDetails");
        (await list.Content.ReadAsStringAsync()).ShouldNotContain("Unsaved");
    }

    [Test]
    public async Task ShouldRefuseAPersonsNumberThatIsNotInTheDocumentsFormat()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");

        using var response = await session.PostAsync("/api/UserDetails", Person(IdentityDocumentType.Cnic, "3520212345671"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldRefuseAForeignDocumentForAPersonAsARegionFeatureNotEnabled()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");

        using var response = await session.PostAsync("/api/UserDetails", Person(IdentityDocumentType.SaudiNationalId, "1234567890"));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("REGION_FEATURE_NOT_ENABLED");
    }

    [Test]
    public async Task ShouldKeepTheStoredNumberWhenAnUpdateDoesNotSendIt()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");
        using var created = await session.PostAsync("/api/UserDetails", Person(IdentityDocumentType.Cnic, "35202-1234567-1"));
        var id = await ReadPersonIdAsync(created);
        var before = await ReadIdentityAsync(id);

        using var response = await session.PutAsync($"/api/UserDetails/{id}", Person(null, null, lastName: "Changed"));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var after = await ReadIdentityAsync(id);
        after.Document.ShouldBe(IdentityDocumentType.Cnic);
        after.Cipher.ShouldBe(before.Cipher);
    }

    [Test]
    public async Task ShouldRemoveTheIdentityDocumentWhenAnUpdateClearsIt()
    {
        using var session = await SignInSchoolAsync("PK", "Pakistan");
        using var created = await session.PostAsync("/api/UserDetails", Person(IdentityDocumentType.Cnic, "35202-1234567-1"));
        var id = await ReadPersonIdAsync(created);

        using var response = await session.PutAsync($"/api/UserDetails/{id}", Person(null, null, clear: true));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await ReadIdentityAsync(id);
        stored.Document.ShouldBeNull();
        stored.Cipher.ShouldBeNull();
    }

    private async Task<HttpSession> SignInSchoolAsync(string countryCode, string countryName)
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        var country = await TestApp.AddCountryAsync(countryCode, countryName, ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("Staff Identity", SchoolDomain);
        using var assign = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = country.PublicId });
        assign.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await TestApp.RunAsUserAsync(school.Id, SchoolAdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(SchoolDomain);
        using var signIn = await session.SignInAsync(SchoolAdminEmail, TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }

    private static object Person(IdentityDocumentType? document, string? number, string lastName = "Khan", bool clear = false) => new
    {
        firstName = "Sara",
        lastName,
        userType = nameof(UserType.Teacher),
        identityDocument = document?.ToString(),
        identityNumber = number,
        clearIdentityDocument = clear,
    };

    private static async Task<Guid> ReadPersonIdAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<Guid>();

    /// <summary>Reads the stored identity fields of one person in the school's own scope, as the tenant filter requires.</summary>
    private async Task<(IdentityDocumentType? Document, string? Cipher, string? Masked)> ReadIdentityAsync(Guid personId)
    {
        var school = await TestApp.FindSchoolIdAsync(SchoolDomain);
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school!.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var person = await context.UserDetails.AsNoTracking().SingleAsync(u => u.PublicId == personId);
        return (person.IdentityDocument, person.IdentityNumberEncrypted, person.IdentityNumberMasked);
    }

    private async Task<string> DecryptAsync(string cipher)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var encryptor = scope.ServiceProvider.GetRequiredService<IFieldEncryptor>();
        return await encryptor.DecryptAsync(cipher, nameof(UserDetails), "identity", CancellationToken.None);
    }
}
