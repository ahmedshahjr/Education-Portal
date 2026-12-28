using System.Runtime.CompilerServices;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Data.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Modules;

/// <summary>
/// The backfill that gives an existing school its core module grants (EDP-111). A school that predates a core module, such as
/// DataLocks or Accounting, has no grant of it, so every request to the module was refused. The backfill adds the grant once,
/// changes nothing when it runs again, and never grants a paid module.
/// </summary>
public class CoreModuleGrantsBackfillTests : TestBase
{
    [Test]
    public async Task ShouldGiveAnExistingSchoolItsCoreModulesAndChangeNothingWhenRunAgain()
    {
        var school = await TestApp.AddSchoolAsync("Backfill One", "backfill-one.localhost");
        await RemoveGrantsAsync(school.Id, ModuleCode.DataLocks, ModuleCode.Accounting);
        (await GrantCountAsync(school.Id, ModuleCode.DataLocks)).ShouldBe(0);

        await RunBackfillAsync();

        (await GrantCountAsync(school.Id, ModuleCode.DataLocks)).ShouldBe(1);
        (await GrantCountAsync(school.Id, ModuleCode.Accounting)).ShouldBe(1);

        await RunBackfillAsync();

        (await GrantCountAsync(school.Id, ModuleCode.DataLocks)).ShouldBe(1);
        (await GrantCountAsync(school.Id, ModuleCode.Accounting)).ShouldBe(1);
    }

    [Test]
    public async Task ShouldNeverGiveASchoolAPaidModuleThatItDoesNotHave()
    {
        var school = await TestApp.AddSchoolAsync("Backfill Two", "backfill-two.localhost");

        await RunBackfillAsync();

        (await GrantCountAsync(school.Id, ModuleCode.Fees)).ShouldBe(0);
    }

    /// <summary>Runs as the runtime role, which row-level security binds, to prove the statement sets the tenant itself (ADR-026).</summary>
    private static async Task RunBackfillAsync()
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await db.Database.ExecuteSqlAsync(FormattableStringFactory.Create(CoreModuleGrantsBackfill.BackfillSql));
    }

    private static async Task RemoveGrantsAsync(int schoolId, params ModuleCode[] codes)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        foreach (var code in codes)
        {
            var moduleId = await db.Modules.Where(m => m.Code == code).Select(m => m.Id).SingleAsync();
            await db.TenantModules
                .Where(t => t.SchoolId == schoolId && t.ModuleId == moduleId)
                .ExecuteDeleteAsync();
        }
    }

    private static async Task<int> GrantCountAsync(int schoolId, ModuleCode code)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var moduleId = await db.Modules.Where(m => m.Code == code).Select(m => m.Id).SingleAsync();
        return await db.TenantModules
            .CountAsync(t => t.SchoolId == schoolId && t.ModuleId == moduleId);
    }
}
