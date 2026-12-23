using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolRoles.Commands.CreateRole;
using EducationPortal.Application.SchoolRoles.Queries.GetRoles;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Application.Users.Dtos;
using EducationPortal.Application.Users.Queries.GetUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.SchoolRoles;

/// <summary>
/// The People (Staff) and Roles (Users &amp; Roles) list queries accept a role with the View right in their module, not only
/// the Administrator role (EDP-7). A user without that right, a school without the module and another school are still refused
/// or see nothing of it.
/// </summary>
public class PeopleAndRolesListRightTests : TestBase
{
    [Test]
    public async Task ShouldListThePeopleOfTheSchoolToAUserWithTheStaffViewRightOnly()
    {
        var school = await TestApp.AddSchoolAsync("People View School", "people-view.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff]);
        var personId = await AddPersonAsAdministratorAsync(school.Id, "people-view.localhost");

        var userId = await TestApp.RunAsUserAsync(school.Id, "hr@people-view.localhost", TestApp.AdministratorPassword, []);
        await GiveViewRightAsync(school.Id, userId, ModuleCode.Staff, "HR Viewer");
        TestApp.UseTenant(school.Id);

        var people = await TestApp.SendAsync<IReadOnlyList<UserDetailsDto>>(new GetUserDetailsQuery());

        people.Select(p => p.Id).ShouldContain(personId);
    }

    [Test]
    public async Task ShouldRefuseThePeopleListToAUserWithNoStaffRight()
    {
        var school = await TestApp.AddSchoolAsync("People Denied School", "people-denied.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff, ModuleCode.Students]);
        await AddPersonAsAdministratorAsync(school.Id, "people-denied.localhost");

        var userId = await TestApp.RunAsUserAsync(school.Id, "reader@people-denied.localhost", TestApp.AdministratorPassword, []);
        await GiveViewRightAsync(school.Id, userId, ModuleCode.Students, "Students Viewer");
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<UserDetailsDto>>(new GetUserDetailsQuery()));
    }

    [Test]
    public async Task ShouldRefuseThePeopleListWhenTheStaffModuleIsOffEvenWithTheRight()
    {
        var school = await TestApp.AddSchoolAsync("People Module Off School", "people-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);

        var userId = await TestApp.RunAsUserAsync(school.Id, "hr@people-module-off.localhost", TestApp.AdministratorPassword, []);
        await GiveViewRightAsync(school.Id, userId, ModuleCode.Staff, "HR Viewer");
        // The master switches the core module off for every school (ADR-009); the right alone does not open it.
        await SwitchModuleAsync(ModuleCode.Staff, active: false);
        try
        {
            TestApp.UseTenant(school.Id);
            await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<UserDetailsDto>>(new GetUserDetailsQuery()));
        }
        finally
        {
            await SwitchModuleAsync(ModuleCode.Staff, active: true);
        }
    }

    [Test]
    public async Task ShouldNotListAnotherSchoolsPeopleToAUserWithTheStaffViewRight()
    {
        var other = await TestApp.AddSchoolAsync("Other People School", "other-people.localhost");
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.Staff]);
        var otherPersonId = await AddPersonAsAdministratorAsync(other.Id, "other-people.localhost");

        var school = await TestApp.AddSchoolAsync("Own People School", "own-people.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff]);
        var userId = await TestApp.RunAsUserAsync(school.Id, "hr@own-people.localhost", TestApp.AdministratorPassword, []);
        await GiveViewRightAsync(school.Id, userId, ModuleCode.Staff, "HR Viewer");
        TestApp.UseTenant(school.Id);

        var people = await TestApp.SendAsync<IReadOnlyList<UserDetailsDto>>(new GetUserDetailsQuery());

        people.Select(p => p.Id).ShouldNotContain(otherPersonId);
    }

    [Test]
    public async Task ShouldListTheRolesToAUserWithTheUsersAndRolesViewRightOnly()
    {
        var school = await TestApp.AddSchoolAsync("Roles View School", "roles-view.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.UsersRoles]);
        var userId = await TestApp.RunAsUserAsync(school.Id, "roles@roles-view.localhost", TestApp.AdministratorPassword, []);
        await GiveViewRightAsync(school.Id, userId, ModuleCode.UsersRoles, "Roles Viewer");
        TestApp.UseTenant(school.Id);

        var roles = await TestApp.SendAsync<IReadOnlyList<EducationPortal.Application.SchoolRoles.Common.SchoolRoleDto>>(new GetRolesQuery());

        roles.Select(r => r.Name).ShouldContain("Roles Viewer");
    }

    [Test]
    public async Task ShouldRefuseTheRolesListToAUserWithNoUsersAndRolesRight()
    {
        var school = await TestApp.AddSchoolAsync("Roles Denied School", "roles-denied.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.UsersRoles, ModuleCode.Staff]);
        var userId = await TestApp.RunAsUserAsync(school.Id, "hr@roles-denied.localhost", TestApp.AdministratorPassword, []);
        await GiveViewRightAsync(school.Id, userId, ModuleCode.Staff, "HR Viewer");
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<EducationPortal.Application.SchoolRoles.Common.SchoolRoleDto>>(new GetRolesQuery()));
    }

    [Test]
    public async Task ShouldRefuseTheRolesListWhenTheUsersAndRolesModuleIsOffEvenWithTheRight()
    {
        var school = await TestApp.AddSchoolAsync("Roles Module Off School", "roles-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff]);
        var userId = await TestApp.RunAsUserAsync(school.Id, "roles@roles-module-off.localhost", TestApp.AdministratorPassword, []);
        await GiveViewRightAsync(school.Id, userId, ModuleCode.UsersRoles, "Roles Viewer");
        await SwitchModuleAsync(ModuleCode.UsersRoles, active: false);
        try
        {
            TestApp.UseTenant(school.Id);
            await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<EducationPortal.Application.SchoolRoles.Common.SchoolRoleDto>>(new GetRolesQuery()));
        }
        finally
        {
            await SwitchModuleAsync(ModuleCode.UsersRoles, active: true);
        }
    }

    [Test]
    public async Task ShouldNotListAnotherSchoolsRolesToAUserWithTheUsersAndRolesViewRight()
    {
        var other = await TestApp.AddSchoolAsync("Other Roles School", "other-roles.localhost");
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.UsersRoles]);
        await TestApp.RunAsUserAsync(other.Id, "admin@other-roles.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(other.Id);
        await TestApp.SendAsync<Guid>(new CreateRoleCommand { Name = "Elsewhere Only", Permissions = [] });

        var school = await TestApp.AddSchoolAsync("Own Roles School", "own-roles.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.UsersRoles]);
        var userId = await TestApp.RunAsUserAsync(school.Id, "roles@own-roles.localhost", TestApp.AdministratorPassword, []);
        await GiveViewRightAsync(school.Id, userId, ModuleCode.UsersRoles, "Roles Viewer");
        TestApp.UseTenant(school.Id);

        var roles = await TestApp.SendAsync<IReadOnlyList<EducationPortal.Application.SchoolRoles.Common.SchoolRoleDto>>(new GetRolesQuery());

        roles.Select(r => r.Name).ShouldNotContain("Elsewhere Only");
    }

    /// <summary>Switches a module on or off in the master catalogue, which every school shares (ADR-009).</summary>
    private static async Task SwitchModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }

    /// <summary>Adds a person to the school as its administrator, then runs as the caller again on that school.</summary>
    private static async Task<Guid> AddPersonAsAdministratorAsync(int schoolId, string domain)
    {
        await TestApp.RunAsUserAsync(schoolId, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Sana", LastName = "Malik", UserType = UserType.Teacher });
    }

    /// <summary>A role with the View right only in the module, on every campus, given to the user.</summary>
    private static async Task GiveViewRightAsync(int schoolId, string userId, ModuleCode moduleCode, string roleName)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, roleName);
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == moduleCode);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        await context.SaveChangesAsync();
    }
}
