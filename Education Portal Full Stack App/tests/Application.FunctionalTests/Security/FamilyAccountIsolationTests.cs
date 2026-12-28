using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Parents;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Parents.Queries.GetMyChildren;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Application.StudentPortal.Queries.GetMyClubs;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Security;

/// <summary>
/// Parents and students hold View rights so their own portals work, so a right alone must never let them into a staff use
/// case (EDP-18, EDP-19).
/// </summary>
public class FamilyAccountIsolationTests : TestBase
{
    [Test]
    public async Task ShouldRefuseAParentAStaffListTheirRoleRightWouldAllowAndStillServeTheirOwnChildren()
    {
        var setUp = await ParentFixtures.SetUpAsync("Family Parent", "family-parent.localhost", ParentFixtures.ModulesWithParentCommunication);
        await GrantViewAsync(setUp.School.Id, setUp.ParentAccountId, ModuleCode.Students, ModuleCode.ParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<object>(new GetStudentDirectoryQuery()));

        var children = await TestApp.SendAsync<object>(new GetMyChildrenQuery());
        children.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRefuseAStudentTheStaffListButNotTheirOwnPortal()
    {
        var setUp = await ParentFixtures.SetUpAsync("Family Student", "family-student.localhost", [.. ParentFixtures.ModulesWithParentCommunication, ModuleCode.Clubs]);
        var accountId = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "family-student.localhost", "ali", setUp.AliId);
        await GrantViewAsync(setUp.School.Id, accountId, ModuleCode.Students, ModuleCode.Clubs);
        TestApp.RunAsExistingUser(setUp.School.Id, accountId, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<object>(new GetStudentDirectoryQuery()));

        var clubs = await TestApp.SendAsync<object>(new GetMyClubsQuery());
        clubs.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldServeTheStaffListToAStaffAccountWithTheSameRight()
    {
        var setUp = await ParentFixtures.SetUpAsync("Family Staff", "family-staff.localhost", ParentFixtures.ModulesWithParentCommunication);
        var accountId = await TestApp.RunAsUserAsync(setUp.School.Id, "office@family-staff.localhost", TestApp.AdministratorPassword, []);
        await GrantViewAsync(setUp.School.Id, accountId, ModuleCode.Students);
        TestApp.RunAsExistingUser(setUp.School.Id, accountId, []);

        var directory = await TestApp.SendAsync<object>(new GetStudentDirectoryQuery());

        directory.ShouldNotBeNull();
    }

    private static async Task GrantViewAsync(int schoolId, string accountId, params ModuleCode[] modules)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, $"Viewer {Guid.NewGuid():N}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId);
        foreach (var code in modules)
        {
            var module = await context.Modules.SingleAsync(m => m.Code == code);
            context.RolePermissions.Add(RolePermission.Create(role, module, campus, true, true, false, false, false, false, false, false));
        }

        context.AccountRoles.Add(AccountRole.Create(schoolId, accountId, role.Id));
        await context.SaveChangesAsync();
    }
}
