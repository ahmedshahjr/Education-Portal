using System.Net;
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

namespace EducationPortal.Application.FunctionalTests.Homerooms;

/// <summary>
/// A teacher with the Academic setup Edit right on one campus only cannot assign a homeroom teacher on another campus over HTTP
/// (AGENTS.md section 2, campuses per user). The campus check is the teacher's campus assignment, so it fails with 403 even though the
/// right and the module are on.
/// </summary>
public class HomeroomCampusDenialTests : TestBase
{
    private const string Domain = "homeroom-campus.localhost";
    private const string TeacherEmail = "teacher@homeroom-campus.local";

    [Test]
    public async Task ShouldRefuseAssigningOnACampusTheTeacherIsNotAssignedTo()
    {
        var school = await TestApp.AddSchoolAsync("Homeroom Campus School", Domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.AcademicSetup]);
        await TestApp.AddAsync(Campus.Create(school.Id, "North", "0002"));
        var mainCampus = await TestApp.MainCampusPublicIdAsync(school.Id);
        var northCampus = await CampusPublicIdAsync(school.Id, "North");
        await MakeTeacherAccountAsync(school.Id, mainCampus);

        var session = TestHttp.CreateDevelopmentSession(Domain);
        using (var response = await session.SignInAsync(TeacherEmail, TestApp.AdministratorPassword))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        // Positive control: on the teacher's own campus the request passes the campus check (the random ids fail later).
        (await session.PostAsync("/api/Homerooms", Assignment(mainCampus))).StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);

        (await session.PostAsync("/api/Homerooms", Assignment(northCampus))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static object Assignment(Guid campus) => new { campusId = campus, classOfferingId = Guid.NewGuid(), section = "A", teacherId = Guid.NewGuid() };

    /// <summary>Creates a teacher account with an Academic setup Edit right on the main campus only, assigned to the main campus only.</summary>
    private static async Task MakeTeacherAccountAsync(int schoolId, Guid mainCampusPublicId)
    {
        var userId = await TestApp.RunAsUserAsync(schoolId, TeacherEmail, TestApp.AdministratorPassword, []);
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var person = UserDetails.Create(schoolId, "Sara", null, "Ali", UserType.Teacher, null);
        context.UserDetails.Add(person);
        var campus = await context.Campuses.SingleAsync(c => c.PublicId == mainCampusPublicId);
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.AcademicSetup);
        var role = SchoolRole.Create(schoolId, "Homeroom teacher");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, false, true, true, true, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> CampusPublicIdAsync(int schoolId, string name)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Name.StartsWith(name)).Select(c => c.PublicId).SingleAsync();
    }
}
