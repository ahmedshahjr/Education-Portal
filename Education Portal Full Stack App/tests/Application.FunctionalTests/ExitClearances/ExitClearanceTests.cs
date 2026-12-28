using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.ExitClearances.Commands.ClearExitDepartment;
using EducationPortal.Application.HrPayroll.Commands.RequestEmployeeLoan;
using EducationPortal.Application.ExitClearances.Commands.CompleteExitClearance;
using EducationPortal.Application.ExitClearances.Commands.StartExitClearance;
using EducationPortal.Application.ExitClearances.Queries.GetExitClearances;
using EducationPortal.Application.ExitClearances.Queries.GetNoDuesCertificate;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffProfile;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.Academics.Commands.CreateCourse;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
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

namespace EducationPortal.Application.FunctionalTests.ExitClearances;

/// <summary>
/// The staff exit with the Library, Inventory and Loans clearance and the principal's sign-off (EDP-54). Covers the order of the
/// sign-offs, the one-open-exit rule, the rights and the denial cases: another school, a campus the user is not assigned to,
/// and a user without the Create or Approve right.
/// </summary>
public class ExitClearanceTests : TestBase
{
    [Test]
    public async Task ShouldCompleteAnExitOnlyOnceAllThreeDepartmentsHaveCleared()
    {
        var school = await SetUpSchoolAsync("Exit Happy", "exit-happy.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Sara", "Ahmed");
        await RequestLoanAsync(campus, teacher);

        var exit = await TestApp.SendAsync<Guid>(Start(campus, teacher));

        // The principal cannot sign off until every department has cleared.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exit }));

        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Library, Remarks = "Two books returned" });
        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Inventory });
        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Loans });

        var cleared = (await ListAsync(campus)).Single();
        cleared.Status.ShouldBe(ExitClearanceStatus.Cleared);
        cleared.Library.Remarks.ShouldBe("Two books returned");

        await TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exit });

        var completed = (await ListAsync(campus)).Single();
        completed.Status.ShouldBe(ExitClearanceStatus.Completed);
        completed.CompletedAt.ShouldNotBeNull();

        // A completed exit is final: no more sign-offs and no second completion.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Library }));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exit }));
    }

    [Test]
    public async Task ShouldListTheLeaversEmployeeCodeFromTheirStaffProfile()
    {
        var school = await SetUpSchoolAsync("Exit Code", "exit-code.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var clerk = await StaffAsync(school.Id, "Hina", "Clerk");
        var profileId = await TestApp.SendAsync<Guid>(new OnboardStaffCommand
        {
            UserDetailsId = clerk,
            CampusId = campus,
            Track = StaffTrack.NonTeaching,
            ContractType = StaffContractType.Permanent,
            DateOfBirth = new DateOnly(1990, 5, 1),
            JoiningDate = new DateOnly(2026, 8, 1),
            Department = NonTeachingDepartment.Accounts,
            Designation = "Accounts Clerk",
            ShiftRoster = ShiftRoster.Morning,
        });
        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = profileId });
        await TestApp.SendAsync<Guid>(Start(campus, clerk));

        var listed = (await ListAsync(campus)).Single();

        listed.EmployeeCode.ShouldBe(profile.EmployeeCode);
        listed.EmployeeCode.ShouldNotBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAStudentAndASecondOpenExitForTheSamePerson()
    {
        var school = await SetUpSchoolAsync("Exit Rules", "exit-rules.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Ali", "Khan");
        var student = await PersonAsync(school.Id, "Zain", UserType.Student);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<Guid>(Start(campus, student)));

        await TestApp.SendAsync<Guid>(Start(campus, teacher));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<Guid>(Start(campus, teacher)));

        // A blank reason is refused before anything is saved.
        var noor = await StaffAsync(school.Id, "Noor", "Ali");
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<Guid>(Start(campus, noor, reason: "   ")));
    }

    [Test]
    public async Task ShouldNotShowOrChangeAnotherSchoolsExitOrOneOnACampusTheUserIsNotAssignedTo()
    {
        var one = await SetUpSchoolAsync("Exit Isolation One", "exit-iso-one.localhost");
        var campusOfOne = await MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var teacherOfOne = await StaffAsync(one.Id, "Ali", "Khan");
        var exitOfOne = await TestApp.SendAsync<Guid>(Start(campusOfOne, teacherOfOne));

        var two = await SetUpSchoolAsync("Exit Isolation Two", "exit-iso-two.localhost");
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exitOfOne }));
        (await ListAsync(null)).ShouldBeEmpty();

        // A user of the first school assigned to no campus is refused (403) on the exit's campus.
        TestApp.UseTenant(one.Id);
        var userId = await TestApp.RunAsUserAsync(one.Id, "clerk@exit-iso-one.localhost", TestApp.AdministratorPassword, []);
        await GiveRightsAsync(one.Id, userId, ModuleCode.HrPayroll, view: true, create: true, approve: true, assignMainCampus: false);
        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exitOfOne, Department = ExitDepartment.Library }));
    }

    [Test]
    public async Task ShouldRefuseStartingAnExitWithoutTheCreateRight()
    {
        var school = await SetUpSchoolAsync("Exit Rights", "exit-rights.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Ali", "Khan");

        // A role that may only view the HR module.
        var userId = await TestApp.RunAsUserAsync(school.Id, "viewer@exit-rights.localhost", TestApp.AdministratorPassword, []);
        await GiveRightsAsync(school.Id, userId, ModuleCode.HrPayroll, view: true, create: false, approve: false, assignMainCampus: true);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(Start(campus, teacher)));
        (await ListAsync(campus)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseCompletingAnExitInsideAClosedPayrollPeriod()
    {
        var school = await SetUpSchoolAsync("Exit Lock", "exit-lock.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Ali", "Khan");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var exit = await TestApp.SendAsync<Guid>(Start(campus, teacher, exitDate: today.AddDays(-10)));
        await ClearAllDepartmentsAsync(exit);

        // The payroll period of the exit date is closed: the final settlement cannot be signed off.
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.HrPayrollRuns, CutoffDate = today.AddDays(-5) });
        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exit }));
        (await ListAsync(campus)).Single().Status.ShouldBe(ExitClearanceStatus.Cleared);

        // Once the cutoff is before the exit date, the principal can complete it.
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.HrPayrollRuns, CutoffDate = today.AddDays(-30), Reason = "Payroll reopened for a correction" });
        await TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exit });
        (await ListAsync(campus)).Single().Status.ShouldBe(ExitClearanceStatus.Completed);
    }

    [Test]
    public async Task ShouldRefuseCompletingAnExitWhileTheStaffMemberStillTeachesACourse()
    {
        var school = await SetUpSchoolAsync("Exit Courses", "exit-courses.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Ali", "Khan");
        var offering = await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 30,
            SeatsAvailable = 30,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });
        await TestApp.SendAsync<Guid>(new CreateCourseCommand { ClassOfferingId = offering, Name = "Mathematics", TeacherId = teacher });

        var exit = await TestApp.SendAsync<Guid>(Start(campus, teacher));
        await ClearAllDepartmentsAsync(exit);

        // A course always has a teacher, so the exit waits until the courses are given to another teacher.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exit }));
        (await ListAsync(campus)).Single().Status.ShouldBe(ExitClearanceStatus.Cleared);
    }

    [Test]
    public async Task ShouldEndTheStaffMembersSessionsWhenTheExitIsCompleted()
    {
        var school = await SetUpSchoolAsync("Exit Sessions", "exit-sessions.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Ali", "Khan");
        var accountId = await CreateAccountAsync(school.Id, teacher, "ali.khan@exit-sessions.localhost");
        var stampBefore = await SecurityStampAsync(accountId);

        var exit = await TestApp.SendAsync<Guid>(Start(campus, teacher));
        await ClearAllDepartmentsAsync(exit);
        await TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exit });

        // A new security stamp makes the staff member's signed-in cookies invalid (SEC-AUTHN-07).
        (await SecurityStampAsync(accountId)).ShouldNotBe(stampBefore);
    }

    [Test]
    public async Task ShouldIssueTheNoDuesCertificateOnlyOnceAllThreeDepartmentsHaveCleared()
    {
        var school = await SetUpSchoolAsync("Exit Certificate", "exit-certificate.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Ali", "Khan");
        await RequestLoanAsync(campus, teacher);
        var exit = await TestApp.SendAsync<Guid>(Start(campus, teacher));

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new GetNoDuesCertificateQuery { ExitId = exit }));

        await ClearAllDepartmentsAsync(exit);
        var certificate = await TestApp.SendAsync<NoDuesCertificateDto>(new GetNoDuesCertificateQuery { ExitId = exit });

        certificate.StaffName.ShouldBe("Ali Khan");
        certificate.SchoolName.ShouldBe("Exit Certificate");
        certificate.Departments.Select(d => d.Department).ShouldBe([ExitDepartment.Library, ExitDepartment.Inventory, ExitDepartment.Loans]);
        certificate.Departments.ShouldAllBe(d => d.Cleared);
    }

    [Test]
    public async Task ShouldRefuseTheNoDuesCertificateToAUserWithoutAccessToTheExitsCampus()
    {
        var school = await SetUpSchoolAsync("Exit Certificate Rights", "exit-certificate-rights.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Ali", "Khan");
        var exit = await TestApp.SendAsync<Guid>(Start(campus, teacher));
        await ClearAllDepartmentsAsync(exit);

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@exit-certificate-rights.localhost", TestApp.AdministratorPassword, []);
        await GiveRightsAsync(school.Id, userId, ModuleCode.HrPayroll, view: true, create: false, approve: false, assignMainCampus: false);
        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new GetNoDuesCertificateQuery { ExitId = exit }));
    }

    private static async Task<string> CreateAccountAsync(int schoolId, Guid person, string email)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var internalId = await context.UserDetails.Where(u => u.PublicId == person).Select(u => u.Id).SingleAsync();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var (result, userId) = await identity.CreatePersonAccountAsync(schoolId, internalId, email, TestApp.AdministratorPassword);
        result.Succeeded.ShouldBeTrue();
        return userId;
    }

    private static async Task<string?> SecurityStampAsync(string accountId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return (await users.FindByIdAsync(accountId))?.SecurityStamp;
    }

    private static async Task ClearAllDepartmentsAsync(Guid exit)
    {
        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Library });
        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Inventory });
        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Loans });
    }

    private static StartExitClearanceCommand Start(Guid campus, Guid staff, string reason = "Resigned to join another school", DateOnly? exitDate = null) =>
        new() { CampusId = campus, StaffId = staff, Type = ExitType.Resignation, ExitDate = exitDate ?? new DateOnly(2026, 6, 30), Reason = reason };

    private static async Task<IReadOnlyList<ExitClearanceDto>> ListAsync(Guid? campus) =>
        await TestApp.SendAsync<IReadOnlyList<ExitClearanceDto>>(new GetExitClearancesQuery { CampusId = campus });

    /// <summary>A loan waiting for a decision keeps the Loans department open until the principal's manual sign-off (EDP-54, EDP-16).</summary>
    private static Task<Guid> RequestLoanAsync(Guid campus, Guid staff) => TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand
    {
        StaffId = staff,
        CampusId = campus,
        Principal = 500m,
        InstallmentCount = 2,
        StartRecoveryMonth = new DateOnly(2027, 2, 1),
        Reason = "Advance.",
    });

    private static async Task<Guid> StaffAsync(int schoolId, string firstName, string lastName) =>
        await PersonAsync(schoolId, firstName, UserType.Teacher, lastName);

    private static async Task<Guid> PersonAsync(int schoolId, string firstName, UserType type, string lastName = "Person")
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var person = UserDetails.Create(schoolId, firstName, null, lastName, type, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        return person.PublicId;
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff, ModuleCode.HrPayroll, ModuleCode.AcademicSetup, ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }

    private static async Task GiveRightsAsync(int schoolId, string userId, ModuleCode code, bool view, bool create, bool approve, bool assignMainCampus)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, $"Rights {code} {Guid.NewGuid():N}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == code);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, view, create, false, false, approve, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Clerk", null, "Member", UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        if (assignMainCampus)
        {
            context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));
        }

        var userManager = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<EducationPortal.Infrastructure.Identity.ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }
}
