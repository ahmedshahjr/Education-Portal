using System.Net;
using System.Net.Http.Json;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.CountryPacks;

/// <summary>
/// Country packs (EDP-26) are read-only in Phase 1 and visible only to the master tenant. A school administrator, on the
/// school's own domain, and an anonymous caller are refused (SEC-AUTHZ-07, SEC-AUTHZ-12).
/// </summary>
public class GetCountryPacksTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string SchoolAdminEmail = "admin@school1.local";

    [Test]
    public async Task ShouldListTheFourPhaseOnePacksForTheMaster()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();

        using var response = await master.GetAsync("/api/CountryPacks");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var packs = await response.Content.ReadFromJsonAsync<List<CountryPackDto>>();
        packs.ShouldNotBeNull();
        packs.Select(p => p.Code).ShouldBe(["AE", CountryPack.GlobalDefaultCode, "PK", "SA"]);
        packs.ShouldAllBe(p => p.Version == 1 && p.IsActive);
    }

    [Test]
    public async Task ShouldCountTheSchoolsBoundToEachPackVersion()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        var pakistan = await TestApp.AddCountryAsync("PK", "Pakistan", ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("School One", "school1.localhost");
        using (var assign = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = pakistan.PublicId }))
        {
            assign.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var response = await master.GetAsync("/api/CountryPacks");

        var packs = await response.Content.ReadFromJsonAsync<List<CountryPackDto>>();
        packs.ShouldNotBeNull();
        packs.Single(p => p.Code == "PK").BoundSchools.ShouldBe(1);
        packs.Single(p => p.Code == "AE").BoundSchools.ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefuseASchoolAdministrator()
    {
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.RunAsUserAsync(school.Id, SchoolAdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        using var session = TestHttp.CreateDevelopmentSession(SchoolDomain);
        using var signIn = await session.SignInAsync(SchoolAdminEmail, TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var response = await session.GetAsync("/api/CountryPacks");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task ShouldRefuseAnAnonymousCaller()
    {
        await TestApp.RunAsAdministratorAsync();
        using var anonymous = TestHttp.CreateDevelopmentSession();

        using var response = await anonymous.GetAsync("/api/CountryPacks");

        response.StatusCode.ShouldBeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }
}
