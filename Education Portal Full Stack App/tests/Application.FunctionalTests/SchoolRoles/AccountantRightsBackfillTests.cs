using System.Runtime.CompilerServices;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolRoles.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Data.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.SchoolRoles;

/// <summary>
/// The backfill that gives the built-in Accountant role of an existing school its Accounting rights (EDP-12). It adds them
/// once, and leaves a role the school emptied or made itself alone.
/// </summary>
public class AccountantRightsBackfillTests : TestBase
{
    [Test]
    public async Task ShouldGiveAnExistingAccountantTheAccountingRightsOnce()
    {
        var school = await TestApp.AddSchoolAsync("Accountant Backfill", "accountant-backfill.localhost");
        var accountantId = await AddRoleAsync(SchoolRole.CreateSystem(school.Id, BuiltInRoles.Accountant));
        await GiveViewAsync(school.Id, accountantId, ModuleCode.Fees);
        var ownId = await AddRoleAsync(SchoolRole.Create(school.Id, "Cashier"));
        await GiveViewAsync(school.Id, ownId, ModuleCode.Fees);

        await RunBackfillAsync();
        await RunBackfillAsync();

        var row = (await RightsAsync(accountantId)).Single(r => r.Module == ModuleCode.Accounting).Row;
        row.AllCampuses.ShouldBeTrue();
        (row.CanView && row.CanCreate && row.CanEdit && row.CanExport).ShouldBeTrue();
        (row.CanDelete || row.CanApprove).ShouldBeFalse();
        (await RightsAsync(ownId)).ShouldHaveSingleItem().Module.ShouldBe(ModuleCode.Fees);
    }

    [Test]
    public async Task ShouldLeaveAnAccountantWithoutFeesRightsAsTheSchoolSetIt()
    {
        var school = await TestApp.AddSchoolAsync("Accountant Emptied", "accountant-emptied.localhost");
        var accountantId = await AddRoleAsync(SchoolRole.CreateSystem(school.Id, BuiltInRoles.Accountant));

        await RunBackfillAsync();

        (await RightsAsync(accountantId)).ShouldBeEmpty();
    }

    /// <summary>Runs as the runtime role, which row-level security binds, to prove the statement sets the tenant itself (ADR-026).</summary>
    private static async Task RunBackfillAsync()
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.ExecuteSqlAsync(FormattableStringFactory.Create(AccountantRightsBackfill.BackfillSql));
    }

    private static async Task<int> AddRoleAsync(SchoolRole role)
    {
        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.SchoolRoles.Add(role);
        await db.SaveChangesAsync();
        return role.Id;
    }

    private static async Task GiveViewAsync(int schoolId, int roleId, ModuleCode code)
    {
        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var role = await db.SchoolRoles.SingleAsync(r => r.Id == roleId);
        var module = await db.Modules.SingleAsync(m => m.Code == code);
        var campus = await db.Campuses.SingleAsync(c => c.SchoolId == schoolId);
        db.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: false, canExport: false, canViewHistory: false));
        await db.SaveChangesAsync();
    }

    private static async Task<IReadOnlyList<(ModuleCode Module, RolePermission Row)>> RightsAsync(int roleId)
    {
        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var rows = await db.RolePermissions.AsNoTracking().Where(p => p.SchoolRoleId == roleId).ToListAsync();
        var codes = await db.Modules.ToDictionaryAsync(m => m.Id, m => m.Code);
        return rows.Select(r => (codes[r.ModuleId], r)).ToList();
    }

    private static IServiceScope MasterScope()
    {
        var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        return scope;
    }
}
