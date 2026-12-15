using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.CountryPacks;

/// <summary>
/// Country packs (EDP-26): the development seed creates AE, SA, PK and GLOBAL_DEFAULT at version 1, once. Packs are platform
/// reference data with no school, so the seed is a plain identity check; their regional contents are TODO.
/// </summary>
public class CountryPackSeedTests : TestBase
{
    [Test]
    public async Task ShouldSeedTheFourPhaseOnePacksAtVersionOne()
    {
        await TestApp.RunAsAdministratorAsync();

        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var packs = await context.CountryPacks.OrderBy(p => p.Code).ToListAsync();

        packs.Select(p => p.Code).ShouldBe(["AE", CountryPack.GlobalDefaultCode, "PK", "SA"]);
        packs.ShouldAllBe(p => p.Version == 1 && p.IsActive);
    }
}
