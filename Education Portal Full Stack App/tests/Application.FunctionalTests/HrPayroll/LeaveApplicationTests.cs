
using EducationPortal.Domain.Leave;
using EducationPortal.Application.HrPayroll.Queries.GetLeaveApplicationDetail;
using EducationPortal.Application.HrPayroll.Commands.CancelLeave;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Users;
using EducationPortal.Application.HrPayroll.Commands.ApplyLeave;
using EducationPortal.Application.HrPayroll.Commands.DecideLeave;
using EducationPortal.Application.HrPayroll.Commands.SetLeaveAllowance;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetLeaveApplications;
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
/// Staff leave applications (EDP-57): a pending application, one Principal decision, no overlap with live leave. Each use
/// case is tested for the valid case, the rejected cases and the denial cases (another school, a campus the user is not
/// assigned to, the HR and payroll module off).
/// </summary>
public class LeaveApplicationTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static int CurrentYear => Today.Year;

    [Test]
    public async Task ShouldApplyAndCountEveryDayWhenTheSchoolHasNoCountry()
    {
        var school = await SetUpSchoolAsync("Leave Count", "leave-count.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Hina", "Teacher");

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand
        {
            StaffId = teacher,
            CampusId = campus,
            Type = LeaveType.Sick,
            StartDate = Today.AddDays(10),
            EndDate = Today.AddDays(12),
            Reason = "Fever, doctor's note attached.",
        });

        var list = await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus });
        var row = list.ShouldHaveSingleItem();
        row.Id.ShouldBe(leave);
        row.StaffName.ShouldBe("Hina Teacher");
        row.BillableDays.ShouldBe(3);
        row.Status.ShouldBe(LeaveStatus.Pending);
    }

    [Test]
    public async Task ShouldApproveAPendingLeaveOnceAndRefuseASecondDecision()
    {
        var school = await SetUpSchoolAsync("Leave Approve", "leave-approve.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Bilal", "Teacher");

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = Today.AddDays(20), EndDate = Today.AddDays(20), Reason = "Family trip." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true, Remarks = "Covered by the deputy." });

        var row = (await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus })).ShouldHaveSingleItem();
        row.Status.ShouldBe(LeaveStatus.Approved);
        row.DecisionRemarks.ShouldBe("Covered by the deputy.");
        (await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = false }))).Errors.ShouldContainKey("Status");
    }

    [Test]
    public async Task ShouldRecordASecurityAuditEventWhenALeaveIsDecided()
    {
        var school = await SetUpSchoolAsync("Leave Audit", "leave-audit.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Nida", "Teacher");

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Casual, StartDate = Today.AddDays(50), EndDate = Today.AddDays(50), Reason = "Appointment." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });

        var entry = await AuditEventAsync(SecurityAuditEventType.LeaveDecided, leave);
        entry.TargetType.ShouldBe(nameof(LeaveApplication));
        entry.Outcome.ShouldBe(SecurityAuditOutcome.Success);
    }

    [Test]
    public async Task ShouldRejectOverlappingLeaveButAllowItAfterARejection()
    {
        var school = await SetUpSchoolAsync("Leave Overlap", "leave-overlap.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Zara", "Teacher");

        TestApp.UseTenant(school.Id);
        var first = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Casual, StartDate = Today.AddDays(30), EndDate = Today.AddDays(32), Reason = "Errand." });
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Casual, StartDate = Today.AddDays(31), EndDate = Today.AddDays(33), Reason = "Another errand." }));

        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = first, Approve = false });
        await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Casual, StartDate = Today.AddDays(31), EndDate = Today.AddDays(33), Reason = "Another errand." });
    }

    [Test]
    public async Task ShouldRefuseAnEndDateBeforeTheStartDate()
    {
        var school = await SetUpSchoolAsync("Leave Dates", "leave-dates.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Kamal", "Teacher");

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<Guid>(new ApplyLeaveCommand
        {
            StaffId = teacher,
            CampusId = campus,
            Type = LeaveType.Sick,
            StartDate = Today.AddDays(12),
            EndDate = Today.AddDays(10),
            Reason = "Wrong order.",
        }));
    }

    [Test]
    public async Task ShouldNotShowOrDecideAnotherSchoolsLeave()
    {
        var one = await SetUpSchoolAsync("Leave Isolation One", "leave-iso-one.localhost");
        var two = await SetUpSchoolAsync("Leave Isolation Two", "leave-iso-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        var staffOfTwo = await AddStaffAsync(two.Id, "Sara", "Other");

        TestApp.UseTenant(two.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = staffOfTwo, CampusId = campusOfTwo, Type = LeaveType.Sick, StartDate = Today.AddDays(40), EndDate = Today.AddDays(40), Reason = "Cold." });

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campusOfTwo }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Leave Campus", "leave-campus.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "clerk@leave-campus.localhost", TestApp.AdministratorPassword, []);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus }));
    }

    [Test]
    public async Task ShouldRefuseTheHrPayrollModuleWhenItIsNotEnabledForTheSchool()
    {
        var school = await TestApp.AddSchoolAsync("Leave Module", "leave-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@leave-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus }));
    }

    /// <summary>Reads the security audit rows of one event type for one target, as the master tenant.</summary>
    [Test]
    public async Task ShouldCancelAnApprovedLeaveWithAReasonAndKeepItsDays()
    {
        var school = await SetUpSchoolAsync("Leave Cancel", "leave-cancel.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Zainab", "Teacher");

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Sick, StartDate = Today.AddDays(10), EndDate = Today.AddDays(12), Reason = "Fever." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true, Remarks = "Get well soon." });
        await TestApp.SendAsync(new CancelLeaveCommand { LeaveId = leave, Reason = "Recovered and back early." });

        var detail = await TestApp.SendAsync<LeaveApplicationDetailDto>(new GetLeaveApplicationDetailQuery { LeaveId = leave });
        detail.Leave.Status.ShouldBe(LeaveStatus.Cancelled);
        detail.CancellationReason.ShouldBe("Recovered and back early.");
        detail.Leave.BillableDays.ShouldBe(3);
        detail.Leave.DecisionRemarks.ShouldBe("Get well soon.");
        (await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new CancelLeaveCommand { LeaveId = leave, Reason = "Again." }))).Errors.ShouldContainKey("Status");
    }

    [Test]
    public async Task ShouldRefuseACancelWithoutAReasonOrOfALeaveThatIsNotApproved()
    {
        var school = await SetUpSchoolAsync("Leave Cancel Refuse", "leave-cancel-refuse.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Yusuf", "Teacher");

        TestApp.UseTenant(school.Id);
        var pending = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Casual, StartDate = Today.AddDays(20), EndDate = Today.AddDays(20), Reason = "Errand." });
        (await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new CancelLeaveCommand { LeaveId = pending, Reason = "Not needed." }))).Errors.ShouldContainKey("Status");

        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = pending, Approve = true });
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new CancelLeaveCommand { LeaveId = pending, Reason = "   " }));
    }

    [Test]
    public async Task ShouldAllowCancelWhenEveryDayOfTheLeaveIsAfterTheCutoff()
    {
        var school = await SetUpSchoolAsync("Leave Cancel Open", "leave-cancel-open.localhost", ModuleCode.DataLocks);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Maha", "Teacher");

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = Today.AddDays(-6), EndDate = Today.AddDays(-5), Reason = "Trip." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.HrStaffAttendanceAndLeaves, CutoffDate = Today.AddDays(-10) });

        await TestApp.SendAsync(new CancelLeaveCommand { LeaveId = leave, Reason = "Changed plans." });
        var row = (await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus })).ShouldHaveSingleItem();
        row.Status.ShouldBe(LeaveStatus.Cancelled);
    }

    [Test]
    public async Task ShouldRefuseCancelWhileTheLeaveDaysAreInAClosedPeriod()
    {
        var school = await SetUpSchoolAsync("Leave Cancel Lock", "leave-cancel-lock.localhost", ModuleCode.DataLocks);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Sadia", "Teacher");

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = Today.AddDays(-6), EndDate = Today.AddDays(-5), Reason = "Trip." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.HrStaffAttendanceAndLeaves, CutoffDate = Today.AddDays(-5) });

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new CancelLeaveCommand { LeaveId = leave, Reason = "Changed plans." }));
    }

    [Test]
    public async Task ShouldRefuseToApplyOrDecideLeaveInAClosedPeriod()
    {
        var school = await SetUpSchoolAsync("Leave Apply Lock", "leave-apply-lock.localhost", ModuleCode.DataLocks);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Nida", "Teacher");

        TestApp.UseTenant(school.Id);
        var pending = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = Today.AddDays(-9), EndDate = Today.AddDays(-8), Reason = "Trip." });
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.HrStaffAttendanceAndLeaves, CutoffDate = Today.AddDays(-5) });

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new DecideLeaveCommand { LeaveId = pending, Approve = true }));
        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = Today.AddDays(-7), EndDate = Today.AddDays(-6), Reason = "Trip." }));
    }

    [Test]
    public async Task ShouldSplitTheCalendarDaysOfALeaveIntoHolidaysAndSandwichedDays()
    {
        var school = await SetUpSchoolAsync("Leave Breakdown", "leave-breakdown.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var campusId = await MainCampusIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Rehan", "Teacher");
        var start = Today.AddDays(14);
        await AddHolidayAsync(school.Id, campusId, start.AddDays(2));

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = start, EndDate = start.AddDays(4), Reason = "Family week." });

        var detail = await TestApp.SendAsync<LeaveApplicationDetailDto>(new GetLeaveApplicationDetailQuery { LeaveId = leave });
        detail.CalendarDays.ShouldBe(5);
        detail.WeekendDays.ShouldBe(0);
        detail.HolidayDays.ShouldBe(1);
        detail.SandwichedDays.ShouldBe(1);
        detail.Leave.BillableDays.ShouldBe(5);
    }

    [Test]
    public async Task ShouldFilterTheLeaveListByTypeAndDates()
    {
        var school = await SetUpSchoolAsync("Leave Filter", "leave-filter.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Maha", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Sick, StartDate = Today.AddDays(10), EndDate = Today.AddDays(10), Reason = "Flu." });
        await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = Today.AddDays(40), EndDate = Today.AddDays(41), Reason = "Holiday." });

        (await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus, Type = LeaveType.Sick })).Select(l => l.Type).ShouldBe([LeaveType.Sick]);
        (await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus, From = Today.AddDays(30), To = Today.AddDays(60) })).Select(l => l.Type).ShouldBe([LeaveType.Annual]);
        (await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus, Track = StaffTrack.NonTeaching })).ShouldBeEmpty();
        (await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus })).Count.ShouldBe(2);
    }

    [Test]
    public async Task ShouldRefuseCancelToAUserWithoutTheApproveRight()
    {
        var school = await SetUpSchoolAsync("Leave Cancel Denied", "leave-cancel-denied.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Tariq", "Teacher");

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Casual, StartDate = Today.AddDays(9), EndDate = Today.AddDays(9), Reason = "Bank." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });

        await TestApp.RunAsUserAsync(school.Id, "clerk@leave-cancel-denied.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new CancelLeaveCommand { LeaveId = leave, Reason = "Not allowed." }));
    }

    [Test]
    public async Task ShouldTurnTheDaysBeyondThePaidAllowanceIntoUnpaidDaysWhenApproved()
    {
        var school = await SetUpSchoolAsync("Leave Unpaid Split", "leave-unpaid-split.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Sana", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new SetLeaveAllowanceCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, Year = CurrentYear, Days = 2 });
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = new DateOnly(CurrentYear, 3, 2), EndDate = new DateOnly(CurrentYear, 3, 6), Reason = "Long trip." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });

        var row = (await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus })).ShouldHaveSingleItem();
        row.BillableDays.ShouldBe(5);
        row.UnpaidDays.ShouldBe(3);
        var detail = await TestApp.SendAsync<LeaveApplicationDetailDto>(new GetLeaveApplicationDetailQuery { LeaveId = leave });
        detail.Leave.UnpaidDays.ShouldBe(3);
    }

    [Test]
    public async Task ShouldNotTurnLeaveIntoUnpaidDaysWhenNoAllowanceIsSetForTheType()
    {
        var school = await SetUpSchoolAsync("Leave No Allowance", "leave-no-allowance.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Zara", "Teacher");

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Casual, StartDate = new DateOnly(CurrentYear, 4, 6), EndDate = new DateOnly(CurrentYear, 4, 8), Reason = "Errand." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });

        var row = (await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus })).ShouldHaveSingleItem();
        row.UnpaidDays.ShouldBe(0);
    }

    [Test]
    public async Task ShouldRecordWhoDecidedAndWhoCancelledAndWhen()
    {
        var school = await SetUpSchoolAsync("Leave History", "leave-history.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Hamza", "Teacher");

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = Today.AddDays(30), EndDate = Today.AddDays(30), Reason = "Trip." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });

        var approved = await TestApp.SendAsync<LeaveApplicationDetailDto>(new GetLeaveApplicationDetailQuery { LeaveId = leave });
        approved.DecidedAt.ShouldNotBeNull();
        approved.CancelledAt.ShouldBeNull();

        await TestApp.SendAsync(new CancelLeaveCommand { LeaveId = leave, Reason = "Trip moved." });
        var cancelled = await TestApp.SendAsync<LeaveApplicationDetailDto>(new GetLeaveApplicationDetailQuery { LeaveId = leave });
        cancelled.CancelledAt.ShouldNotBeNull();
        cancelled.CancelledByName.ShouldBeNull();
    }

    [Test]
    public async Task ShouldSplitAWeekendLeaveIntoWeekendAndSandwichedDays()
    {
        var country = await AddWeekendCountryAsync();
        var school = await SetUpSchoolInCountryAsync("Leave Weekend", "leave-weekend.localhost", country);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Noor", "Teacher");

        var friday = Today.AddDays(60);
        while (friday.DayOfWeek != DayOfWeek.Friday)
        {
            friday = friday.AddDays(1);
        }

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = friday, EndDate = friday.AddDays(3), Reason = "Long weekend." });

        var detail = await TestApp.SendAsync<LeaveApplicationDetailDto>(new GetLeaveApplicationDetailQuery { LeaveId = leave });
        detail.CalendarDays.ShouldBe(4);
        detail.WeekendDays.ShouldBe(2);
        detail.HolidayDays.ShouldBe(0);
        detail.SandwichedDays.ShouldBe(2);
        detail.Leave.BillableDays.ShouldBe(4);
    }

    [Test]
    public async Task ShouldRefuseDecidingYourOwnLeave()
    {
        var school = await SetUpSchoolAsync("Leave Own", "leave-own.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var principal = await AddStaffAsync(school.Id, "Farah", "Principal");
        await PersonAccountFixtures.LinkAccountAsync("admin@leave-own.localhost", await PersonKeyAsync(principal));

        TestApp.UseTenant(school.Id);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = principal, CampusId = campus, Type = LeaveType.Annual, StartDate = Today.AddDays(15), EndDate = Today.AddDays(15), Reason = "Own leave." });

        var refused = await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true }));
        refused.Errors.ShouldContainKey("Status");
        (await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetLeaveApplicationsQuery { CampusId = campus })).ShouldHaveSingleItem().Status.ShouldBe(LeaveStatus.Pending);
    }

    [Test]
    public async Task ShouldShowThePaidDaysLeftOnTheDetail()
    {
        var school = await SetUpSchoolAsync("Leave Left", "leave-left.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Omar", "Teacher");
        var day = new DateOnly(CurrentYear + 1, 3, 2);

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new SetLeaveAllowanceCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, Year = day.Year, Days = 10 });
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = day, EndDate = day.AddDays(2), Reason = "Trip." });

        (await TestApp.SendAsync<LeaveApplicationDetailDto>(new GetLeaveApplicationDetailQuery { LeaveId = leave })).RemainingDays.ShouldBe(10);
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });
        (await TestApp.SendAsync<LeaveApplicationDetailDto>(new GetLeaveApplicationDetailQuery { LeaveId = leave })).RemainingDays.ShouldBe(7);
    }

    private static async Task<int> AddWeekendCountryAsync()
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var country = Country.Create("ZW", "Weekend Land", new[] { "en" }, "en", "UTC", "USD");
        country.SetRegionalSettings(2, null, DayOfWeek.Monday, new[] { DayOfWeek.Saturday, DayOfWeek.Sunday });
        context.Countries.Add(country);
        await context.SaveChangesAsync(CancellationToken.None);
        return country.Id;
    }

    private static async Task<EntityIds> SetUpSchoolInCountryAsync(string name, string domain, int countryId)
    {
        var school = await TestApp.AddSchoolAsync(name, domain, countryId);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task AddHolidayAsync(int schoolId, int campusId, DateOnly day)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.Holidays.Add(Holiday.Create(schoolId, campusId, "Founders Day", day, day, HolidayType.School, HolidayAudience.Staff, isTentative: false));
        await context.SaveChangesAsync();
    }

    private static async Task<int> MainCampusIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.Id).SingleAsync();
    }

    private static async Task<SecurityAuditEvent> AuditEventAsync(SecurityAuditEventType eventType, Guid target)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents.SingleAsync(e => e.EventType == eventType && e.TargetId == target.ToString());
    }

    /// <summary>Creates a school with the HR and payroll module and an administrator.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain, params ModuleCode[] extraModules)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll, .. extraModules]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<Guid> AddStaffAsync(int schoolId, string firstName, string lastName)
    {
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = UserType.Teacher });
    }

    private static async Task<int> PersonKeyAsync(Guid publicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.UserDetails.Where(u => u.PublicId == publicId).Select(u => u.Id).SingleAsync();
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
