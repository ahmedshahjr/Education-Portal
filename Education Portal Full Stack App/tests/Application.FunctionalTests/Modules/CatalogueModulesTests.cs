using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Modules;

/// <summary>
/// Every module in the code catalogue has a row in the database, so a module added after the first deployment (EDP-6) is
/// not refused with MODULE_NOT_ENABLED. The migration CatalogueModulesAdded inserts the rows that staging lacked; this
/// test checks the rows the catalogue declares, with the same core and default flags.
/// </summary>
public class CatalogueModulesTests : TestBase
{
    [Test]
    public async Task ShouldHaveEveryCatalogueModuleWithItsCoreAndDefaultFlags()
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var rows = await context.Modules.AsNoTracking().ToDictionaryAsync(m => m.Code);

        foreach (var expected in ModuleCatalog.CreateModules())
        {
            rows.ContainsKey(expected.Code).ShouldBeTrue($"Module {expected.Code} is missing from the database.");
            rows[expected.Code].IsCore.ShouldBe(expected.IsCore);
            rows[expected.Code].IsDefaultEnabled.ShouldBe(expected.IsDefaultEnabled);
        }
    }
}
