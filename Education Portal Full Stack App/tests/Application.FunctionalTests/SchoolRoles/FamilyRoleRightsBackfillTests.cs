using System.Runtime.CompilerServices;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Data.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.SchoolRoles;

/// <summary>The backfill that gives the Parent and Student roles of existing schools their portal rights (EDP-19, EDP-62).</summary>
public class FamilyRoleRightsBackfillTests : TestBase
{
    [Test]
    public async Task ShouldAddThePortalRightsOnceToTheSystemRolesOfAnExistingSchool()
    {
        var school = await TestApp.AddSchoolAsync("Family Backfill", "family-backfill.localhost");
        var parentId = await AddSystemRoleAsync(school.Id, "Parent", ModuleCode.ParentCommunication);
        var studentId = await AddSystemRoleAsync(school.Id, "Student", ModuleCode.Attendance);

        await RunBackfillAsync();
        await RunBackfillAsync();

        var parent = await RightsAsync(parentId);
        parent[ModuleCode.Lms].ShouldBe((true, false));
        parent[ModuleCode.ParentCommunication].ShouldBe((true, true));
        parent.Count.ShouldBe(2);

        var student = await RightsAsync(studentId);
        student[ModuleCode.Clubs].ShouldBe((true, false));
        student.Count.ShouldBe(2);
    }

    [Test]
    public async Task ShouldLeaveARoleASchoolMadeItselfAlone()
    {
        var school = await TestApp.AddSchoolAsync("Family Custom", "family-custom.localhost");
        var customId = await AddRoleAsync(school.Id, SchoolRole.Create(school.Id, "Parent"), ModuleCode.ParentCommunication);

        await RunBackfillAsync();

        var rights = await RightsAsync(customId);
        rights.Keys.ShouldBe([ModuleCode.ParentCommunication]);
        rights[ModuleCode.ParentCommunication].ShouldBe((true, false));
    }

    private static Task<int> AddSystemRoleAsync(int schoolId, string name, ModuleCode viewed) =>
        AddRoleAsync(schoolId, SchoolRole.CreateSystem(schoolId, name), viewed);

    private static async Task<int> AddRoleAsync(int schoolId, SchoolRole role, ModuleCode viewed)
    {
        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.SchoolRoles.Add(role);
        await db.SaveChangesAsync();

        var module = await db.Modules.SingleAsync(m => m.Code == viewed);
        var campus = await db.Campuses.SingleAsync(c => c.SchoolId == schoolId);
        db.RolePermissions.Add(RolePermission.Create(role, module, campus, true, true, false, false, false, false, false, false));
        await db.SaveChangesAsync();
        return role.Id;
    }

    private static async Task<Dictionary<ModuleCode, (bool View, bool Create)>> RightsAsync(int roleId)
    {
        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.RolePermissions
            .Where(p => p.SchoolRoleId == roleId)
            .Join(db.Modules, p => p.ModuleId, m => m.Id, (p, m) => new { m.Code, p.CanView, p.CanCreate })
            .ToDictionaryAsync(x => x.Code, x => (x.CanView, x.CanCreate));
    }

    /// <summary>Runs as the runtime role, which row-level security binds, to prove the statement sets the tenant itself (ADR-026).</summary>
    private static async Task RunBackfillAsync()
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await db.Database.ExecuteSqlAsync(FormattableStringFactory.Create(FamilyRoleRightsBackfill.BackfillSql));
    }

    private static IServiceScope MasterScope()
    {
        var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        return scope;
    }
}
