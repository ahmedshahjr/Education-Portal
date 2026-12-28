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
/// The backfill that lets the built-in roles of an existing school read the campus list (EDP-37). It adds the View right once, to
/// the built-in roles that need it only, and leaves a role the school made itself alone.
/// </summary>
public class RoleCampusViewBackfillTests : TestBase
{
    [Test]
    public async Task ShouldGiveTheCoordinatorCampusViewOnceAndLeaveOtherRolesAlone()
    {
        var school = await TestApp.AddSchoolAsync("Role Backfill", "role-backfill.localhost");
        var coordinatorId = await AddRoleAsync(school.Id, SchoolRole.CreateSystem(school.Id, BuiltInRoles.AcademicCoordinator));
        var teacherId = await AddRoleAsync(school.Id, SchoolRole.CreateSystem(school.Id, BuiltInRoles.Teacher));
        var ownId = await AddRoleAsync(school.Id, SchoolRole.Create(school.Id, "Reception"));

        await RunBackfillAsync();
        await RunBackfillAsync();

        var added = (await CampusRightsAsync(coordinatorId)).ShouldHaveSingleItem();
        added.CanView.ShouldBeTrue();
        added.CanEdit.ShouldBeFalse();
        added.AllCampuses.ShouldBeTrue();
        (await CampusRightsAsync(teacherId)).ShouldBeEmpty();
        (await CampusRightsAsync(ownId)).ShouldBeEmpty();
    }

    /// <summary>Runs as the runtime role, which row-level security binds, to prove the statement sets the tenant itself (ADR-026).</summary>
    private static async Task RunBackfillAsync()
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.ExecuteSqlAsync(FormattableStringFactory.Create(ExamCorrectionsAndRoleCampusView.BackfillSql));
    }

    /// <summary>Adds a role with a right on the Exams module only, as the built-in roles were before the backfill.</summary>
    private static async Task<int> AddRoleAsync(int schoolId, SchoolRole role)
    {
        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.SchoolRoles.Add(role);
        await db.SaveChangesAsync();
        var module = await db.Modules.SingleAsync(m => m.Code == ModuleCode.Exams);
        var campus = await db.Campuses.SingleAsync(c => c.SchoolId == schoolId);
        db.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: true, canEdit: true, canDelete: false, canApprove: false, canExport: false, canViewHistory: false));
        await db.SaveChangesAsync();
        return role.Id;
    }

    private static async Task<IReadOnlyList<RolePermission>> CampusRightsAsync(int roleId)
    {
        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var moduleId = await db.Modules.Where(m => m.Code == ModuleCode.Campus).Select(m => m.Id).SingleAsync();
        return await db.RolePermissions.AsNoTracking().Where(p => p.SchoolRoleId == roleId && p.ModuleId == moduleId).ToListAsync();
    }

    private static IServiceScope MasterScope()
    {
        var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        return scope;
    }
}
