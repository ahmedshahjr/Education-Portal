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
/// The backfill that fills the built-in Admissions Officer role an existing school got without rights (EDP-7). It fills an
/// empty built-in role once, and leaves a role with any right, or a role the school made itself, alone.
/// </summary>
public class AdmissionsOfficerRightsBackfillTests : TestBase
{
    [Test]
    public async Task ShouldFillAnEmptyAdmissionsOfficerOnceWithItsStartingRights()
    {
        var school = await TestApp.AddSchoolAsync("Officer Backfill", "officer-backfill.localhost");
        var officerId = await AddRoleAsync(SchoolRole.CreateSystem(school.Id, BuiltInRoles.AdmissionsOfficer));
        var ownId = await AddRoleAsync(SchoolRole.Create(school.Id, "Reception"));

        await RunBackfillAsync();
        await RunBackfillAsync();

        var rights = await RightsAsync(officerId);
        rights.Select(r => r.Module).ShouldBe([ModuleCode.Campus, ModuleCode.Students, ModuleCode.Admissions], ignoreOrder: true);
        rights.ShouldAllBe(r => r.Row.AllCampuses && r.Row.CanView && !r.Row.CanDelete);
        rights.Where(r => r.Module != ModuleCode.Campus).ShouldAllBe(r => r.Row.CanCreate && r.Row.CanEdit);
        rights.Single(r => r.Module == ModuleCode.Campus).Row.CanEdit.ShouldBeFalse();
        (await RightsAsync(ownId)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldLeaveAnAdmissionsOfficerWithAnyRightAsTheSchoolSetIt()
    {
        var school = await TestApp.AddSchoolAsync("Officer Kept", "officer-kept.localhost");
        var officerId = await AddRoleAsync(SchoolRole.CreateSystem(school.Id, BuiltInRoles.AdmissionsOfficer));
        await GiveViewAsync(school.Id, officerId, ModuleCode.Students);

        await RunBackfillAsync();

        (await RightsAsync(officerId)).ShouldHaveSingleItem().Row.CanEdit.ShouldBeFalse();
    }

    /// <summary>Runs as the runtime role, which row-level security binds, to prove the statement sets the tenant itself (ADR-026).</summary>
    private static async Task RunBackfillAsync()
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.ExecuteSqlAsync(FormattableStringFactory.Create(AdmissionsOfficerRightsBackfill.BackfillSql));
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
