using System.Net;
using System.Net.Http.Json;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.CountryPacks;

/// <summary>
/// The master portal's required clearances per country pack (EDP-53): add, list, remove, the rejected values, and the denial
/// of a school administrator and an anonymous caller (SEC-AUTHZ-07).
/// </summary>
public class ClearanceRequirementTests : TestBase
{
    private const string Url = "/api/CountryPacks/AE/clearance-requirements";

    [Test]
    public async Task ShouldAddListAndRemoveARequirementForTheMaster()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();

        using var added = await master.PostAsync(Url, new { type = "WorkPermit", track = "NonTeaching", department = "Transport" });
        added.StatusCode.ShouldBe(HttpStatusCode.OK);
        var id = await added.Content.ReadFromJsonAsync<Guid>();

        var row = (await ListAsync(master)).ShouldHaveSingleItem();
        row.ShouldBe(new ClearanceRequirementDto(id, ClearanceType.WorkPermit, StaffTrack.NonTeaching, NonTeachingDepartment.Transport));

        using var removed = await master.DeleteAsync($"{Url}/{id}");
        removed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ListAsync(master)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseADuplicateEvenWithoutATrack()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        using var first = await master.PostAsync(Url, new { type = "PoliceClearance" });
        first.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var second = await master.PostAsync(Url, new { type = "PoliceClearance" });

        second.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ListAsync(master)).Count.ShouldBe(1);
    }

    [TestCase("PoliceClearance", "Teaching", "Library")]
    [TestCase("PoliceClearance", null, "Library")]
    public async Task ShouldRefuseADepartmentOutsideTheNonTeachingTrack(string type, string? track, string department)
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();

        using var response = await master.PostAsync(Url, new { type, track, department });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldAnswerNotFoundForAnUnknownPackOrRequirement()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();

        using var unknownPack = await master.PostAsync("/api/CountryPacks/ZZ/clearance-requirements", new { type = "PoliceClearance" });
        using var unknownRow = await master.DeleteAsync($"{Url}/{Guid.NewGuid()}");

        unknownPack.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        unknownRow.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldRefuseASchoolAdministratorAndAnAnonymousCaller()
    {
        var school = await TestApp.AddSchoolAsync("School One", "school1.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@school1.local", TestApp.AdministratorPassword, [Roles.Administrator]);
        using var session = TestHttp.CreateDevelopmentSession("school1.localhost");
        using var signIn = await session.SignInAsync("admin@school1.local", TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var anonymous = TestHttp.CreateDevelopmentSession();

        using var list = await session.GetAsync(Url);
        using var add = await session.PostAsync(Url, new { type = "PoliceClearance" });
        using var remove = await session.DeleteAsync($"{Url}/{Guid.NewGuid()}");
        using var anonymousList = await anonymous.GetAsync(Url);

        list.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        add.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        remove.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        anonymousList.StatusCode.ShouldBeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }

    private static async Task<List<ClearanceRequirementDto>> ListAsync(HttpSession master)
    {
        using var response = await master.GetAsync(Url);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<List<ClearanceRequirementDto>>(CommercialHttp.Json))!;
    }
}
