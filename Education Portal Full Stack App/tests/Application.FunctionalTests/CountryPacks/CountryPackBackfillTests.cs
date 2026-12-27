using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.CountryPacks;

/// <summary>
/// The start-up seed binds a school that has no country pack (EDP-5): to the pack of its country, or to
/// <c>GLOBAL_DEFAULT</c> without a country. A school that is already bound keeps its binding.
/// </summary>
public class CountryPackBackfillTests : TestBase
{
    [Test]
    public async Task ShouldBindAnUnboundSchoolToThePackOfItsCountry()
    {
        await TestApp.RunAsAdministratorAsync();
        var pakistan = await TestApp.AddCountryAsync("PK", "Pakistan", ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("School One", "school1.localhost");
        await ClearBindingAsync(school.Id, pakistan.Id);

        await RunSeedAsync();

        (await ReadBindingAsync(school.Id)).ShouldBe(("PK", 1));
    }

    [Test]
    public async Task ShouldBindAnUnboundSchoolWithoutCountryToGlobalDefault()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", "school1.localhost");
        await ClearBindingAsync(school.Id, countryId: null);

        await RunSeedAsync();

        (await ReadBindingAsync(school.Id)).ShouldBe((CountryPack.GlobalDefaultCode, 1));
    }

    [Test]
    public async Task ShouldKeepAnExistingBinding()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", "school1.localhost");
        using (var scope = FunctionalTestSetup.ScopeFactory.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var bound = await context.Schools.SingleAsync(s => s.Id == school.Id);
            bound.BindCountryPack("AE", 1);
            await context.SaveChangesAsync();
        }

        await RunSeedAsync();

        (await ReadBindingAsync(school.Id)).ShouldBe(("AE", 1));
    }

    private static async Task RunSeedAsync()
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CountryPackSeeder>().SeedAsync();
    }

    private static async Task ClearBindingAsync(int schoolId, int? countryId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Schools.Where(s => s.Id == schoolId).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.CountryPackCode, (string?)null)
            .SetProperty(x => x.CountryPackVersion, (int?)null)
            .SetProperty(x => x.CountryId, countryId));
    }

    private static async Task<(string? Code, int? Version)> ReadBindingAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var school = await context.Schools.SingleAsync(s => s.Id == schoolId);
        return (school.CountryPackCode, school.CountryPackVersion);
    }
}
