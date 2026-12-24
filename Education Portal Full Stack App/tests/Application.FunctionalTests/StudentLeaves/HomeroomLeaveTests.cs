using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.Academics.Commands.SetSectionRoster;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Parents;
using EducationPortal.Application.Homerooms.Commands.AssignHomeroomTeacher;
using EducationPortal.Application.StudentLeaves.Commands.DecideHomeroomLeave;
using EducationPortal.Application.StudentLeaves.Queries.GetHomeroomLeaveRequests;
using EducationPortal.Application.StudentLeaves.Queries.GetStudentLeaveRequests;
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
/// A homeroom teacher approves or rejects the leave of a student on the roster of their own section (EDP-63). A student off the
/// roster, and an administrator who is not the homeroom teacher, are refused. The teacher's list holds only their roster's leaves.
/// </summary>
public class HomeroomLeaveTests : TestBase
{
    [Test]
    public async Task ShouldLetTheHomeroomTeacherApproveTheLeaveOfAStudentOnTheirRoster()
    {
        var (setUp, leaveId, teacherAccount) = await SetUpAsync("Homeroom Approve", "homeroom-approve.localhost", rosterHasAli: true);
        TestApp.RunAsExistingUser(setUp.School.Id, teacherAccount, [Roles.Administrator]);

        await TestApp.SendAsync(new DecideHomeroomLeaveCommand { LeaveId = leaveId, Approve = true, Remarks = "  Enjoy  " });

        var mine = await TestApp.SendAsync<IReadOnlyList<StudentLeaveRequestDto>>(new GetHomeroomLeaveRequestsQuery());
        mine.Single().Status.ShouldBe(LeaveStatus.Approved);
        mine.Single().DecisionRemarks.ShouldBe("Enjoy");
        var audit = await TestApp.FindAuditEventsAsync(teacherAccount);
        audit.ShouldContain(e => e.EventType == SecurityAuditEventType.LeaveDecided);
    }

    [Test]
    public async Task ShouldRefuseAStudentNotOnTheHomeroomRoster()
    {
        var (setUp, leaveId, teacherAccount) = await SetUpAsync("Homeroom Off Roster", "homeroom-off-roster.localhost", rosterHasAli: false);
        TestApp.RunAsExistingUser(setUp.School.Id, teacherAccount, [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new DecideHomeroomLeaveCommand { LeaveId = leaveId, Approve = true }));
        (await TestApp.SendAsync<IReadOnlyList<StudentLeaveRequestDto>>(new GetHomeroomLeaveRequestsQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAnAdministratorWhoIsNotTheHomeroomTeacher()
    {
        var (setUp, leaveId, _) = await SetUpAsync("Homeroom Not Teacher", "homeroom-not-teacher.localhost", rosterHasAli: true);
        // The school's administrator holds every right, but is not the homeroom teacher of Ali's section.
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new DecideHomeroomLeaveCommand { LeaveId = leaveId, Approve = true }));
        (await TestApp.SendAsync<IReadOnlyList<StudentLeaveRequestDto>>(new GetHomeroomLeaveRequestsQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAHomeroomDecisionInALockedAttendanceLeavePeriod()
    {
        var (setUp, leaveId, teacherAccount) = await SetUpAsync("Homeroom Locked", "homeroom-locked.localhost", rosterHasAli: true);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = setUp.CampusId,
            Section = DataLockSection.AttendanceStudentLeaves,
            CutoffDate = DataLockRules.Today(TimeProvider.System),
        });

        TestApp.RunAsExistingUser(setUp.School.Id, teacherAccount, [Roles.Administrator]);
        await Should.ThrowAsync<DataLockViolationException>(() =>
            TestApp.SendAsync(new DecideHomeroomLeaveCommand { LeaveId = leaveId, Approve = true }));
        (await TestApp.SendAsync<IReadOnlyList<StudentLeaveRequestDto>>(new GetHomeroomLeaveRequestsQuery())).Single().Status.ShouldBe(LeaveStatus.Pending);
    }

    /// <summary>
    /// A school with Ali's leave request, a section A of Ali's class, a homeroom teacher for it and an account linked to that
    /// teacher. Ali is put on the section's roster only when asked.
    /// </summary>
    private static async Task<(ParentSetup SetUp, Guid LeaveId, string TeacherAccount)> SetUpAsync(string name, string domain, bool rosterHasAli)
    {
        var setUp = await ParentFixtures.SetUpAsync(name, domain, ParentFixtures.ModulesWithParentCommunication);
        var leaveId = await ParentFixtures.ApplyLeaveForAliAsync(setUp);
        var offeringId = await OfferingPublicIdAsync(setUp.School.Id);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        var sectionId = await TestApp.SendAsync<Guid>(new CreateSectionCommand { ClassOfferingId = offeringId, Name = "A" });
        if (rosterHasAli)
        {
            await TestApp.SendAsync(new SetSectionRosterCommand { SectionId = sectionId, StudentIds = [setUp.AliId] });
        }

        var teacher = UserDetails.Create(setUp.School.Id, "Omar", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        await TestApp.SendAsync<Guid>(new AssignHomeroomTeacherCommand
        {
            CampusId = setUp.CampusId,
            ClassOfferingId = offeringId,
            Section = "A",
            TeacherId = teacher.PublicId,
        });
        var teacherAccount = await LinkNewAccountToPersonAsync(setUp.School.Id, teacher.PublicId, $"omar@{domain}");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        return (setUp, leaveId, teacherAccount);
    }

    private static async Task<Guid> OfferingPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.ClassOfferings.Where(o => o.SchoolId == schoolId).Select(o => o.PublicId).SingleAsync();
    }

    /// <summary>Creates the login account of an existing person of the school, as staff do, and returns its id.</summary>
    private static async Task<string> LinkNewAccountToPersonAsync(int schoolId, Guid person, string email)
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
}
