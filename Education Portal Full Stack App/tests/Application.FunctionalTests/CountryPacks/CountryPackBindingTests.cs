using System.Globalization;
using System.Net;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.CountryPacks;

/// <summary>
/// A school is bound to the active country pack of its country when the master assigns the country, and to
/// <c>GLOBAL_DEFAULT</c> when the country has no active pack or the school has none (EDP-26). The master tenant
/// alone changes the country (SEC-AUTHZ-07).
/// </summary>
public class CountryPackBindingTests : TestBase
{
    [Test]
    public async Task ShouldBindASchoolToTheActivePackOfItsCountry()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        var pakistan = await TestApp.AddCountryAsync("PK", "Pakistan", ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("School One", "school1.localhost");

        using var assign = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = pakistan.PublicId });

        assign.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadBindingAsync(school.Id)).ShouldBe(("PK", 1));
    }

    [Test]
    public async Task ShouldBindToGlobalDefaultWhenTheCountryHasNoPackOrNoCountry()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        var unitedStates = await TestApp.AddCountryAsync("US", "United States", ["en"], "en", "America/New_York", "USD");
        var school = await TestApp.AddSchoolAsync("School One", "school1.localhost");

        using var noPack = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = unitedStates.PublicId });
        noPack.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadBindingAsync(school.Id)).ShouldBe((CountryPack.GlobalDefaultCode, 1));

        using var noCountry = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = (Guid?)null });
        noCountry.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadBindingAsync(school.Id)).ShouldBe((CountryPack.GlobalDefaultCode, 1));
    }

    [Test]
    public async Task ShouldFallBackToGlobalDefaultWhenTheCountryPackIsDeprecated()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        var pakistan = await TestApp.AddCountryAsync("PK", "Pakistan", ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("School One", "school1.localhost");

        using (var scope = FunctionalTestSetup.ScopeFactory.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            (await context.CountryPacks.SingleAsync(p => p.Code == "PK")).Deprecate();
            await context.SaveChangesAsync();
        }

        using var assign = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = pakistan.PublicId });

        assign.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadBindingAsync(school.Id)).ShouldBe((CountryPack.GlobalDefaultCode, 1));
    }

    [Test]
    public async Task ShouldRecordTheBoundPackWhenASchoolsCountryChanges()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        var pakistan = await TestApp.AddCountryAsync("PK", "Pakistan", ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("School One", "school1.localhost");

        using var assign = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = pakistan.PublicId });

        assign.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadBindingRecordsAsync(school.Id)).ShouldContain("Country pack PK version 1.");
    }

    private static async Task<List<string?>> ReadBindingRecordsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var id = schoolId.ToString(CultureInfo.InvariantCulture);
        return await context.SecurityAuditEvents.AsNoTracking()
            .Where(e => e.EventType == SecurityAuditEventType.SchoolCountryChanged && e.TargetId == id)
            .Select(e => e.Details)
            .ToListAsync();
    }

    private static async Task<(string? Code, int? Version)> ReadBindingAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var school = await context.Schools.SingleAsync(s => s.Id == schoolId);
        return (school.CountryPackCode, school.CountryPackVersion);
    }
}
