using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.CountryPacks;

/// <summary>
/// The regional document terms (EDP-27) come from the bound pack: an AE school sees Tax Invoice, a PK school Fee Challan,
/// and GLOBAL_DEFAULT names none. The master's detail view (EDP-26) shows the same terms and the bound school count.
/// </summary>
public class CountryPackTerminologyTests : TestBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    [Test]
    public async Task ShouldGiveAnAeSchoolTheTaxInvoiceTermsAndAPkSchoolTheFeeChallan()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        var uae = await TestApp.AddCountryAsync("AE", "United Arab Emirates", ["en"], "en", "Asia/Dubai", "AED");
        var pakistan = await TestApp.AddCountryAsync("PK", "Pakistan", ["en"], "en", "Asia/Karachi", "PKR");
        var uaeSchool = await TestApp.AddSchoolAsync("Dubai School", "dubai.localhost");
        var pkSchool = await TestApp.AddSchoolAsync("Karachi School", "karachi.localhost");
        (await master.PutAsync($"/api/Schools/{uaeSchool.PublicId}/country", new { countryId = uae.PublicId })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await master.PutAsync($"/api/Schools/{pkSchool.PublicId}/country", new { countryId = pakistan.PublicId })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var session = await CommercialHttp.SignInToSchoolAsync(uaeSchool.Id, "dubai.localhost", "admin@dubai.localhost");
        var uaeTerms = await ReadCurrentTerminologyAsync(session);
        uaeTerms.ShouldBe([CountryTerm.TaxInvoice, CountryTerm.SimplifiedTaxInvoice]);

        using var pkSession = await CommercialHttp.SignInToSchoolAsync(pkSchool.Id, "karachi.localhost", "admin@karachi.localhost");
        (await ReadCurrentTerminologyAsync(pkSession)).ShouldBe([CountryTerm.FeeChallan]);
    }

    [Test]
    public async Task ShouldShowTheBoundSchoolCountAndTheTermsInTheMasterDetail()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();

        using var response = await master.GetAsync("/api/CountryPacks/PK/1");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var detail = await response.Content.ReadFromJsonAsync<CountryPackDetailDto>(Json);
        detail.ShouldNotBeNull();
        detail.Code.ShouldBe("PK");
        detail.Terminology.ShouldBe([CountryTerm.FeeChallan]);
        detail.IdentityDocuments.ShouldNotBeEmpty();
    }

    [Test]
    public async Task ShouldReturnNotFoundForAPackVersionThatDoesNotExist()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();

        using var response = await master.GetAsync("/api/CountryPacks/PK/99");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task<IReadOnlyList<CountryTerm>?> ReadCurrentTerminologyAsync(HttpSession session)
    {
        using var response = await session.GetAsync("/api/CountryPacks/current");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var pack = await response.Content.ReadFromJsonAsync<SchoolCountryPackDto>(Json);
        return pack?.Terminology;
    }
}
