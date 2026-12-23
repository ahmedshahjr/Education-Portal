using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Parents;
using EducationPortal.Application.Parents.Commands.ApplyStudentLeave;
using EducationPortal.Application.StudentLeaves.Commands.DecideStudentLeave;
using EducationPortal.Application.StudentLeaves.Queries.GetStudentLeaveRequests;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentLeaves;

/// <summary>
/// Staff approve or reject a child's leave request (EDP-65). A decision is final, it is recorded with the decider and the
/// remarks, another school and a school without the Parent communication module are refused, and an approver without the
/// request's campus is refused.
/// </summary>
public class DecideStudentLeaveTests : TestBase
{
    private static readonly ModuleCode[] ModulesWithParentCommunication =
    [
        ModuleCode.Lms, ModuleCode.Attendance, ModuleCode.Exams, ModuleCode.Timetable, ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.ParentCommunication,
    ];

    /// <summary>Sets up a school whose linked parent has applied for leave for Ali, and returns the request's public id.</summary>
    private static async Task<(ParentSetup SetUp, Guid LeaveId)> ApplyLeaveAsync(string name, string domain)
    {
        var setUp = await ParentFixtures.SetUpAsync(name, domain, ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = setUp.AliId, CampusIds = [setUp.CampusId] });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var leaveId = await TestApp.SendAsync<Guid>(new ApplyStudentLeaveCommand
        {
            StudentId = setUp.AliId, StartDate = new DateOnly(2027, 1, 10), EndDate = new DateOnly(2027, 1, 12), Reason = "Family wedding",
        });

        await LinkAccountToPersonAsync(setUp.School.Id, setUp.SubmitterId, "Decider");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        return (setUp, leaveId);
    }

    private static async Task<LeaveRow> ReadSingleAsync(Guid studentId)
    {
        var rows = await TestApp.SendAsync<IReadOnlyList<StudentLeaveRequestDto>>(new GetStudentLeaveRequestsQuery());
        var row = rows.Single(r => r.StudentId == studentId);
        return new LeaveRow(row.Status, row.DecisionRemarks);
    }

    private sealed record LeaveRow(LeaveStatus Status, string? DecisionRemarks);

    [Test]
    public async Task ShouldApproveAPendingLeaveAndKeepTheRemarks()
    {
        var (setUp, leaveId) = await ApplyLeaveAsync("Leave Approve", "leave-approve.localhost");

        await TestApp.SendAsync(new DecideStudentLeaveCommand { LeaveId = leaveId, Approve = true, Remarks = "  Enjoy the trip  " });

        var row = await ReadSingleAsync(setUp.AliId);
        row.Status.ShouldBe(LeaveStatus.Approved);
        row.DecisionRemarks.ShouldBe("Enjoy the trip");
    }

    [Test]
    public async Task ShouldRejectAPendingLeaveWithoutRemarks()
    {
        var (setUp, leaveId) = await ApplyLeaveAsync("Leave Reject", "leave-reject.localhost");

        await TestApp.SendAsync(new DecideStudentLeaveCommand { LeaveId = leaveId, Approve = false });

        var row = await ReadSingleAsync(setUp.AliId);
        row.Status.ShouldBe(LeaveStatus.Rejected);
        row.DecisionRemarks.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseASecondDecisionOnTheSameLeave()
    {
        var (setUp, leaveId) = await ApplyLeaveAsync("Leave Twice", "leave-twice.localhost");
        await TestApp.SendAsync(new DecideStudentLeaveCommand { LeaveId = leaveId, Approve = true });

        await Should.ThrowAsync<InvalidOperationException>(() =>
            TestApp.SendAsync(new DecideStudentLeaveCommand { LeaveId = leaveId, Approve = false }));

        (await ReadSingleAsync(setUp.AliId)).Status.ShouldBe(LeaveStatus.Approved);
    }

    [Test]
    public async Task ShouldRefuseALeaveOfAnotherSchool()
    {
        var (_, leaveId) = await ApplyLeaveAsync("Leave Owner", "leave-owner.localhost");
        var other = await ParentFixtures.SetUpAsync("Leave Other", "leave-other.localhost", ModulesWithParentCommunication);
        await LinkAccountToPersonAsync(other.School.Id, other.SubmitterId, "Other");
        TestApp.RunAsExistingUser(other.School.Id, other.SubmitterId, [Roles.Administrator]);

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync(new DecideStudentLeaveCommand { LeaveId = leaveId, Approve = true }));
    }

    [Test]
    public async Task ShouldRefuseTheDecisionWhenTheParentCommunicationModuleIsOff()
    {
        // The fixture's default modules leave Parent communication off, so the module check refuses before the leave is read.
        var setUp = await ParentFixtures.SetUpAsync("Leave Module Off", "leave-module-off.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync(new DecideStudentLeaveCommand { LeaveId = Guid.NewGuid(), Approve = true }));

        refused.ModuleCode.ShouldBe(ModuleCode.ParentCommunication);
    }

    [Test]
    public async Task ShouldRefuseADecisionByAnApproverWithoutTheRequestsCampus()
    {
        var (setUp, leaveId) = await ApplyLeaveAsync("Leave Campus Denied", "leave-campus-denied.localhost");
        var userId = await TestApp.RunAsUserAsync(setUp.School.Id, "approver@leave-campus-denied.localhost", TestApp.AdministratorPassword, []);
        await GiveApproveWithoutCampusAsync(setUp.School.Id, userId);
        TestApp.UseTenant(setUp.School.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new DecideStudentLeaveCommand { LeaveId = leaveId, Approve = true }));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        (await ReadSingleAsync(setUp.AliId)).Status.ShouldBe(LeaveStatus.Pending);
    }

    private static async Task GiveApproveWithoutCampusAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Leave approver");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.ParentCommunication);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: true, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        await LinkAccountToPersonAsync(schoolId, userId, "Office");
    }

    /// <summary>Gives the account a staff person, the way a decision looks up who made it.</summary>
    private static async Task LinkAccountToPersonAsync(int schoolId, string userId, string lastName)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var person = UserDetails.Create(schoolId, "Staff", null, lastName, UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
    }
}
