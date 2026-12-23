using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolPublicPage.Queries.GetClassOfferings;
using EducationPortal.Application.Schools.Commands.UpdateSchoolDetails;
using EducationPortal.Application.Schools.Queries.GetSchoolDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Schools;

/// <summary>
/// School details and class offerings need the School module and the matching right: View to read, Edit to change school
/// details. A user without the right is refused with 403 (SEC-AUTHZ-02). Administrators keep their access.
/// </summary>
public class SchoolDetailsRightsTests : TestBase
{
    [Test]
    public async Task ShouldLetAUserWithTheSchoolViewRightReadDetailsButNotChangeThem()
    {
        var school = await SetUpSchoolAsync("School View", "school-view.localhost");
        TestApp.UseTenant(school.Id);
        var userId = await TestApp.RunAsUserAsync(school.Id, "viewer@school-view.localhost", TestApp.AdministratorPassword, []);
        await GiveSchoolViewRightAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        (await TestApp.SendAsync<SchoolDetailsDto>(new GetSchoolDetailsQuery())).ShouldNotBeNull();
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new UpdateSchoolDetailsCommand()));
    }

    [Test]
    public async Task ShouldRefuseSchoolDetailsAndClassOfferingsWithoutTheSchoolViewRight()
    {
        var school = await SetUpSchoolAsync("School None", "school-none.localhost");
        await TestApp.RunAsUserAsync(school.Id, "nobody@school-none.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new GetSchoolDetailsQuery()));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new GetClassOfferingsQuery()));
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.School]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    /// <summary>Gives the account a role with the School right on every campus, and makes it a person of the school.</summary>
    private static async Task GiveSchoolViewRightAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "School viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.School);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true,
            canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: false, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "School", null, "Viewer", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }
}
