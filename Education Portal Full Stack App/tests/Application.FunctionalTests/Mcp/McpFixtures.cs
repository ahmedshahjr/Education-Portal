using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Mcp.Commands.SetGlobalMcp;
using EducationPortal.Application.Mcp.Commands.SetSchoolMcp;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPortal.Application.FunctionalTests.Mcp;

/// <summary>Set-up shared by the MCP tests (ADR-029): a school with its administrator, and a staff member with chosen rights.</summary>
internal static class McpFixtures
{
    public sealed record School(int Id, Guid PublicId, string? Domain, string AdminAccount, int CampusRowId, Guid CampusId);

    public static async Task<School> SchoolAsync(string name, string? domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        var admin = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain ?? "hosted.localhost"}", TestApp.AdministratorPassword, [Domain.Constants.Roles.Administrator]);

        return new School(
            school.Id, school.PublicId, domain, admin,
            await TestApp.MainCampusIdAsync(school.Id), await TestApp.MainCampusPublicIdAsync(school.Id));
    }

    /// <summary>A school with AI tool access on for the platform and the school; runs as its administrator.</summary>
    public static async Task<School> OpenSchoolAsync(string name, string? domain)
    {
        var school = await SchoolAsync(name, domain);
        await TestApp.SendAsync(new SetSchoolMcpCommand(true));
        await TestApp.RunAsAdministratorAsync();
        await TestApp.SendAsync(new SetGlobalMcpCommand(true));
        AsAdministrator(school);
        return school;
    }

    public static void AsAdministrator(School school) =>
        TestApp.RunAsExistingUser(school.Id, school.AdminAccount, [Domain.Constants.Roles.Administrator]);

    /// <summary>A second campus of the school.</summary>
    public static async Task<(int RowId, Guid PublicId)> AddCampusAsync(School school, string name)
    {
        using var scope = SystemScope(out var context);
        var campus = Campus.Create(school.Id, name, "0002");
        context.Campuses.Add(campus);
        await context.SaveChangesAsync();
        return (campus.Id, campus.PublicId);
    }

    /// <summary>A staff account with one role in one module, assigned to the main campus. The test then runs as that account.</summary>
    public static async Task<string> RunAsStaffAsync(
        School school, ModuleCode code, bool view = false, bool create = false, bool edit = false)
    {
        var account = await TestApp.RunAsUserAsync(school.Id, $"staff-{Guid.NewGuid():N}@{school.Domain}", TestApp.DefaultUserPassword, []);
        using var scope = SystemScope(out var context);

        var role = SchoolRole.Create(school.Id, $"MCP {Guid.NewGuid():N}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == code);
        var campus = await context.Campuses.SingleAsync(c => c.Id == school.CampusRowId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, view, create, edit, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(school.Id, account, role.Id));

        var person = UserDetails.Create(school.Id, "Staff", null, "Member", UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(school.Id, person.Id, campus.Id));

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByIdAsync(account) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await users.UpdateAsync(user);
        await context.SaveChangesAsync();

        TestApp.RunAsExistingUser(school.Id, account, []);
        return account;
    }

    private static IServiceScope SystemScope(out ApplicationDbContext context)
    {
        var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return scope;
    }
}
