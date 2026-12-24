using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.HrPayroll.Commands.ApplyLeave;
using EducationPortal.Application.HrPayroll.Commands.DecideLeave;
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
        await Should.ThrowAsync<InvalidOperationException>(() => TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = false }));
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
        await Should.ThrowAsync<InvalidOperationException>(() => TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Casual, StartDate = Today.AddDays(31), EndDate = Today.AddDays(33), Reason = "Another errand." }));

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
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new ApplyLeaveCommand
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
    private static async Task<SecurityAuditEvent> AuditEventAsync(SecurityAuditEventType eventType, Guid target)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents.SingleAsync(e => e.EventType == eventType && e.TargetId == target.ToString());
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
