using EducationPortal.Application.Campuses.Commands.DeleteCampus;
using EducationPortal.Application.Campuses.Common;
using EducationPortal.Application.Campuses.Queries.GetCampuses;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Campuses;

/// <summary>
/// Campus pages and actions need the Campus module and the matching right: View to list, Create, Edit and Delete to change.
/// A user without the right is refused with 403 (SEC-AUTHZ-02). Administrators keep their access.
/// </summary>
public class CampusRightsTests : TestBase
{
    [Test]
    public async Task ShouldLetAUserWithTheCampusViewRightListCampusesButNotDeleteThem()
    {
        var school = await SetUpSchoolAsync("Campus View", "campus-view.localhost");
        TestApp.UseTenant(school.Id);
        var userId = await TestApp.RunAsUserAsync(school.Id, "viewer@campus-view.localhost", TestApp.AdministratorPassword, []);
        await GiveCampusViewRightAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        (await TestApp.SendAsync<IReadOnlyList<CampusDto>>(new GetCampusesQuery())).ShouldNotBeEmpty();
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new DeleteCampusCommand { CampusId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldRefuseListingCampusesWithoutTheCampusViewRight()
    {
        var school = await SetUpSchoolAsync("Campus None", "campus-none.localhost");
        TestApp.UseTenant(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "nobody@campus-none.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<CampusDto>>(new GetCampusesQuery()));
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Campus]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    /// <summary>Gives the account a role with the Campus View right on every campus, and makes it a person of the school.</summary>
    private static async Task GiveCampusViewRightAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Campus viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Campus);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Campus", null, "Viewer", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }
}
