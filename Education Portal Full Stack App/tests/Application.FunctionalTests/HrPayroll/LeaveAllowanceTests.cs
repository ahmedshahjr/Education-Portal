using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.HrPayroll.Commands.ApplyLeave;
using EducationPortal.Application.HrPayroll.Commands.DecideLeave;
using EducationPortal.Application.HrPayroll.Commands.SetLeaveAllowance;
using EducationPortal.Application.HrPayroll.Queries.GetLeaveBalance;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// The per-person leave allowance and the leave balance (EDP-63). The balance is the allowance minus the approved leave days
/// that start in the year. Each use case is tested for the valid case, the rejected cases and the denial cases (another
/// school, a campus the user is not assigned to, the HR and payroll module off).
/// </summary>
public class LeaveAllowanceTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static int CurrentYear => Today.Year;

    [Test]
    public async Task ShouldSetAnAllowanceAndShowTheBalanceAfterApprovedLeave()
    {
        var school = await SetUpSchoolAsync("Balance Basic", "balance-basic.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Ayesha", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new SetLeaveAllowanceCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, Year = CurrentYear, Days = 20 });
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = new DateOnly(CurrentYear, 3, 2), EndDate = new DateOnly(CurrentYear, 3, 4), Reason = "Family visit." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });

        var balance = await TestApp.SendAsync<IReadOnlyList<LeaveBalanceDto>>(new GetLeaveBalanceQuery { StaffId = teacher, CampusId = campus, Year = CurrentYear });
        var annual = balance.Single(b => b.Type == LeaveType.Annual);
        annual.Allowance.ShouldBe(20);
        annual.Used.ShouldBe(3);
        annual.Remaining.ShouldBe(17);
    }

    [Test]
    public async Task ShouldNotCountPendingLeaveAgainstTheBalance()
    {
        var school = await SetUpSchoolAsync("Balance Pending", "balance-pending.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Usman", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new SetLeaveAllowanceCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Sick, Year = CurrentYear, Days = 10 });
        await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Sick, StartDate = Today.AddDays(40), EndDate = Today.AddDays(41), Reason = "Flu." });

        var sick = (await TestApp.SendAsync<IReadOnlyList<LeaveBalanceDto>>(new GetLeaveBalanceQuery { StaffId = teacher, CampusId = campus, Year = CurrentYear }))
            .Single(b => b.Type == LeaveType.Sick);
        sick.Used.ShouldBe(0);
        sick.Remaining.ShouldBe(10);
    }

    [Test]
    public async Task ShouldChangeTheSameAllowanceInsteadOfAddingAnother()
    {
        var school = await SetUpSchoolAsync("Balance Change", "balance-change.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Zara", "Teacher");

        TestApp.UseTenant(school.Id);
        var first = await TestApp.SendAsync<Guid>(new SetLeaveAllowanceCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Casual, Year = CurrentYear, Days = 5 });
        var second = await TestApp.SendAsync<Guid>(new SetLeaveAllowanceCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Casual, Year = CurrentYear, Days = 8 });

        second.ShouldBe(first);
        var casual = (await TestApp.SendAsync<IReadOnlyList<LeaveBalanceDto>>(new GetLeaveBalanceQuery { StaffId = teacher, CampusId = campus, Year = CurrentYear }))
            .Single(b => b.Type == LeaveType.Casual);
        casual.Allowance.ShouldBe(8);
    }

    [Test]
    public async Task ShouldShowNoBalanceForALeaveTypeWithoutAnAllowance()
    {
        var school = await SetUpSchoolAsync("Balance None", "balance-none.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Omar", "Teacher");

        TestApp.UseTenant(school.Id);
        var parental = (await TestApp.SendAsync<IReadOnlyList<LeaveBalanceDto>>(new GetLeaveBalanceQuery { StaffId = teacher, CampusId = campus, Year = CurrentYear }))
            .Single(b => b.Type == LeaveType.Parental);
        parental.Allowance.ShouldBeNull();
        parental.Remaining.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAnAllowanceOutsideTheAllowedDays()
    {
        var invalid = new SetLeaveAllowanceCommand { StaffId = Guid.NewGuid(), CampusId = Guid.NewGuid(), Type = LeaveType.Annual, Year = CurrentYear, Days = LeaveAllowance.MaxDays + 1 };
        var result = await new SetLeaveAllowanceCommandValidator().ValidateAsync(invalid);
        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldNotSetAnAllowanceForAnotherSchoolsStaff()
    {
        var one = await SetUpSchoolAsync("Allowance Iso One", "allowance-iso-one.localhost");
        var two = await SetUpSchoolAsync("Allowance Iso Two", "allowance-iso-two.localhost");
        var campusOfOne = await MainCampusPublicIdAsync(one.Id);
        var staffOfTwo = await AddStaffAsync(two.Id, "Sana", "Other");

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(new SetLeaveAllowanceCommand { StaffId = staffOfTwo, CampusId = campusOfOne, Type = LeaveType.Annual, Year = CurrentYear, Days = 9 }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedToForTheBalance()
    {
        var school = await SetUpSchoolAsync("Balance Campus", "balance-campus.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Rabia", "Teacher");
        await TestApp.RunAsUserAsync(school.Id, "clerk@balance-campus.localhost", TestApp.AdministratorPassword, []);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<LeaveBalanceDto>>(new GetLeaveBalanceQuery { StaffId = teacher, CampusId = campus, Year = CurrentYear }));
    }

    [Test]
    public async Task ShouldRefuseTheHrPayrollModuleWhenItIsNotEnabledForTheSchool()
    {
        var school = await TestApp.AddSchoolAsync("Balance Module", "balance-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@balance-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<LeaveBalanceDto>>(new GetLeaveBalanceQuery { StaffId = Guid.NewGuid(), CampusId = campus, Year = CurrentYear }));
    }

    /// <summary>Creates a school with the HR and payroll module and an administrator.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<Guid> AddStaffAsync(int schoolId, string firstName, string lastName)
    {
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = UserType.Teacher });
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
