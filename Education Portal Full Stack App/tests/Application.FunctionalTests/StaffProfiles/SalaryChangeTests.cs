using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StaffProfiles.Commands.DecideSalaryChange;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.StaffProfiles.Commands.RequestSalaryChange;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Application.StaffProfiles.Queries.GetSalaryChanges;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffProfile;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StaffProfiles;

/// <summary>
/// Salary changes with owner dual control (EDP-52): a request needs a second person with the Approve right to take effect.
/// The requester can never approve it, only one request may be pending per staff member, and the amount must be above zero.
/// The other school's staff, a campus the user is not assigned to, and a switched-off HR &amp; Payroll module are refused.
/// </summary>
public class SalaryChangeTests : TestBase
{
    private static readonly DateOnly Dob = new(1990, 5, 1);
    private static readonly DateOnly Joining = new(2026, 8, 1);

    [Test]
    public async Task ShouldSetTheSalaryOnlyWhenASecondPersonApproves()
    {
        var school = await SetUpSchoolAsync("Salary Approve", "salary-approve.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Hina", "Khan", UserType.Teacher);
        var staffId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));

        var changeId = await TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = staffId, Amount = 85000.5m });
        var before = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = staffId });
        before.MonthlySalary.ShouldBeNull();

        await RunAsSecondApproverAsync(school.Id);
        await TestApp.SendAsync(new DecideSalaryChangeCommand { ChangeId = changeId, Approve = true });

        var after = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = staffId });
        after.MonthlySalary.ShouldBe(85000.50m);
        var history = await TestApp.SendAsync<IReadOnlyList<SalaryChangeDto>>(new GetSalaryChangesQuery { StaffId = staffId });
        history.Single().Status.ShouldBe(SalaryChangeStatus.Approved);
        history.Single().Amount.ShouldBe(85000.50m);
    }

    [Test]
    public async Task ShouldRefuseTheRequesterApprovingTheirOwnChange()
    {
        var school = await SetUpSchoolAsync("Salary Own", "salary-own.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Sara", "Ahmed", UserType.Teacher);
        var staffId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));
        var changeId = await TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = staffId, Amount = 50000m });

        var refused = await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new DecideSalaryChangeCommand { ChangeId = changeId, Approve = true }));

        refused.Errors.ShouldContainKey(nameof(DecideSalaryChangeCommand.ChangeId));
        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = staffId });
        profile.MonthlySalary.ShouldBeNull();
    }

    [Test]
    public async Task ShouldLeaveTheSalaryUnchangedWhenASecondPersonRejects()
    {
        var school = await SetUpSchoolAsync("Salary Reject", "salary-reject.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Bilal", "Hassan", UserType.Teacher);
        var staffId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));
        var changeId = await TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = staffId, Amount = 60000m });

        await RunAsSecondApproverAsync(school.Id);
        await TestApp.SendAsync(new DecideSalaryChangeCommand { ChangeId = changeId, Approve = false });

        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = staffId });
        profile.MonthlySalary.ShouldBeNull();
        var history = await TestApp.SendAsync<IReadOnlyList<SalaryChangeDto>>(new GetSalaryChangesQuery { StaffId = staffId });
        history.Single().Status.ShouldBe(SalaryChangeStatus.Rejected);
    }

    [Test]
    public async Task ShouldAllowOnlyOnePendingRequestPerStaffMember()
    {
        var school = await SetUpSchoolAsync("Salary Pending", "salary-pending.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Omar", "Farooq", UserType.Teacher);
        var staffId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));
        await TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = staffId, Amount = 40000m });

        var second = await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = staffId, Amount = 45000m }));

        second.Errors.ShouldContainKey(nameof(RequestSalaryChangeCommand.Amount));
    }

    [Test]
    public async Task ShouldRefuseAZeroAndAnAmountAboveTheLimit()
    {
        var school = await SetUpSchoolAsync("Salary Bounds", "salary-bounds.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Yusuf", "Tariq", UserType.Teacher);
        var staffId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));

        var zero = await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = staffId, Amount = 0m }));
        zero.Errors.ShouldContainKey(nameof(RequestSalaryChangeCommand.Amount));

        var tooHigh = await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = staffId, Amount = StaffSalaryChange.MaxAmount + 1m }));
        tooHigh.Errors.ShouldContainKey(nameof(RequestSalaryChangeCommand.Amount));

        // The boundary: the maximum is accepted.
        await TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = staffId, Amount = StaffSalaryChange.MaxAmount });
    }

    [Test]
    public async Task ShouldNotFindAStaffMemberOfAnotherSchool()
    {
        var school = await SetUpSchoolAsync("Salary Owner", "salary-owner.localhost");
        var other = await SetUpSchoolAsync("Salary Outsider", "salary-outsider.localhost");
        TestApp.UseTenant(other.Id);
        var (otherCampus, _) = await MainCampusAsync(other.Id);
        var outsider = await AddPersonAsync("Hassan", "Ali", UserType.Teacher);
        var otherStaff = await TestApp.SendAsync<Guid>(TeachingCommand(outsider, otherCampus));
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = otherStaff, Amount = 30000m }));
    }

    [Test]
    public async Task ShouldRefuseARequestForACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Salary Campus", "salary-campus.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Maryam", "Noor", UserType.Teacher);
        var staffId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));

        // The clerk has the Edit right on every campus but is assigned to none; the clerk signs in last.
        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@salary-campus.localhost", TestApp.AdministratorPassword, []);
        await GiveEditRightsAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = staffId, Amount = 30000m }));
    }

    [Test]
    public async Task ShouldRefuseSalaryChangesWhenTheHrPayrollModuleIsOff()
    {
        var school = await SetUpSchoolAsync("Salary Module", "salary-module.localhost");

        // Switched off before any request, so no entitlement of this school is cached yet (the module check runs first).
        await SwitchModuleAsync(ModuleCode.HrPayroll, active: false);
        try
        {
            TestApp.UseTenant(school.Id);
            await Should.ThrowAsync<ModuleNotEnabledException>(() =>
                TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = Guid.NewGuid(), Amount = 30000m }));
        }
        finally
        {
            await SwitchModuleAsync(ModuleCode.HrPayroll, active: true);
        }
    }

    /// <summary>Signs in as a second administrator of the school, who can approve a change another person requested.</summary>
    private static async Task RunAsSecondApproverAsync(int schoolId)
    {
        await TestApp.RunAsUserAsync(schoolId, $"approver@{SchoolDomain(schoolId)}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(schoolId);
    }

    private static string SchoolDomain(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return context.Schools.Single(s => s.Id == schoolId).Domain ?? throw new InvalidOperationException("The school has no domain.");
    }

    private static OnboardStaffCommand TeachingCommand(Guid person, Guid campusId) => new()
    {
        UserDetailsId = person,
        CampusId = campusId,
        Track = StaffTrack.Teaching,
        ContractType = StaffContractType.Permanent,
        DateOfBirth = Dob,
        JoiningDate = Joining,
        HighestQualification = "MSc Mathematics",
        MaxWeeklyPeriods = 24,
        SubstituteEligible = true,
    };

    private static async Task<Guid> AddPersonAsync(string firstName, string lastName, UserType type) =>
        await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = type });

    private static async Task<(Guid PublicId, string Code)> MainCampusAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        return (campus.PublicId, campus.Code);
    }

    /// <summary>A role with the Edit right on HR &amp; Payroll, on every campus, but no campus assignment for the user.</summary>
    private static async Task GiveEditRightsAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, "Payroll Clerk");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.HrPayroll);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, true, true, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        await context.SaveChangesAsync();
    }

    private static async Task SwitchModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }

    /// <summary>A school with the HR &amp; Payroll and Staff modules and an administrator.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll, ModuleCode.Staff]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }
}
