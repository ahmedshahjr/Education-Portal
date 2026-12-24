using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.StudentAdmissions.Dtos;
using EducationPortal.Application.StudentAdmissions.Commands.UnmaskStudentIdentityNumber;
using EducationPortal.Application.StudentAdmissions.Queries.GetStudentAdmission;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentAdmissions;

/// <summary>
/// Admitting a student and reading an admission form need the Students module and the matching right (Create, View), not the
/// Administrator role. A user without the right is refused with 403 (SEC-AUTHZ-02).
/// </summary>
public class StudentAdmissionRightsTests : TestBase
{
    [Test]
    public async Task ShouldLetAUserWithTheStudentsCreateRightAdmitAStudent()
    {
        var school = await SetUpSchoolAsync("Admission Create", "admission-create.localhost");
        TestApp.UseTenant(school.Id);
        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@admission-create.localhost", TestApp.AdministratorPassword, []);
        await GiveStudentsRightsAsync(school.Id, userId, canView: true, canCreate: true);
        TestApp.UseTenant(school.Id);

        var student = await TestApp.SendAsync<Guid>(Admission("Ali", "Khan"));

        student.ShouldNotBe(Guid.Empty);
        (await TestApp.SendAsync<StudentAdmissionDto>(new GetStudentAdmissionQuery(student))).ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRefuseAnAdmissionWithoutTheCreateRight()
    {
        var school = await SetUpSchoolAsync("Admission Refused", "admission-refused.localhost");
        TestApp.UseTenant(school.Id);
        var viewer = await TestApp.RunAsUserAsync(school.Id, "viewer@admission-refused.localhost", TestApp.AdministratorPassword, []);
        await GiveStudentsRightsAsync(school.Id, viewer, canView: true, canCreate: false);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(Admission("Sara", "Ahmed")));
    }

    [Test]
    public async Task ShouldRefuseReadingAnAdmissionWithoutTheViewRight()
    {
        var school = await SetUpSchoolAsync("Admission Read Refused", "admission-read-refused.localhost");
        TestApp.UseTenant(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "nobody@admission-read-refused.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StudentAdmissionDto>(new GetStudentAdmissionQuery(Guid.NewGuid())));
    }

    [Test]
    public async Task ShouldRefuseRevealingAStudentsNumberWithoutTheUnmaskRight()
    {
        var school = await SetUpSchoolAsync("Admission Unmask Refused", "admission-unmask-refused.localhost");
        TestApp.UseTenant(school.Id);
        var viewer = await TestApp.RunAsUserAsync(school.Id, "viewer@admission-unmask-refused.localhost", TestApp.AdministratorPassword, []);
        await GiveStudentsRightsAsync(school.Id, viewer, canView: true, canCreate: true);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<string>(new UnmaskStudentIdentityNumberCommand { Id = Guid.NewGuid() }));
    }

    private static CreateStudentAdmissionCommand Admission(string firstName, string lastName) => new()
    {
        FirstName = firstName,
        LastName = lastName,
        DateOfBirth = new DateOnly(2015, 4, 1),
        Gender = Gender.Female,
        FatherName = "Test Father",
        Nationality = "Pakistani",
        Address = "1 Test Road",
        City = "Lahore",
        ClassApplied = "Class 1",
        GuardianPhone = "+15555550100",
        AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
    };

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    /// <summary>Gives the account a role with the Students View and, when asked, Create rights on every campus, and makes it a person of the school.</summary>
    private static async Task GiveStudentsRightsAsync(int schoolId, string userId, bool canView, bool canCreate)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, $"Students {(canCreate ? "creator" : "viewer")}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Students);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView, canCreate, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Front", null, "Desk", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }
}
