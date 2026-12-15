using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.CountryPacks;

/// <summary>
/// A school reads the country pack it is bound to (EDP-27). It sees its own pack only; an unbound school gets 204 No Content, and
/// an anonymous caller is refused (SEC-AUTHZ-12).
/// </summary>
public class GetSchoolCountryPackTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string SchoolAdminEmail = "admin@school1.local";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    [Test]
    public async Task ShouldReturnThePackTheSchoolIsBoundTo()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        var pakistan = await TestApp.AddCountryAsync("PK", "Pakistan", ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        using var assign = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = pakistan.PublicId });
        assign.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await TestApp.RunAsUserAsync(school.Id, SchoolAdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        using var session = TestHttp.CreateDevelopmentSession(SchoolDomain);
        using var signIn = await session.SignInAsync(SchoolAdminEmail, TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var response = await session.GetAsync("/api/CountryPacks/current");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var pack = await response.Content.ReadFromJsonAsync<SchoolCountryPackDto>(Json);
        pack.ShouldNotBeNull();
        pack.Code.ShouldBe("PK");
        pack.Name.ShouldBe("Pakistan");
        pack.Version.ShouldBe(1);
        pack.IdentityDocuments.ShouldBe([IdentityDocumentType.Cnic]);
    }

    [Test]
    public async Task ShouldReturnNoContentForASchoolThatIsNotBoundToAPackYet()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.RunAsUserAsync(school.Id, SchoolAdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        using var session = TestHttp.CreateDevelopmentSession(SchoolDomain);
        using var signIn = await session.SignInAsync(SchoolAdminEmail, TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var response = await session.GetAsync("/api/CountryPacks/current");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task ShouldRefuseAnAnonymousCaller()
    {
        await TestApp.RunAsAdministratorAsync();
        using var anonymous = TestHttp.CreateDevelopmentSession();

        using var response = await anonymous.GetAsync("/api/CountryPacks/current");

        response.StatusCode.ShouldBeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }
}
