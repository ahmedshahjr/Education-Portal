using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Parents.Commands.ApplyStudentLeave;
using EducationPortal.Application.Parents.Commands.CancelStudentLeave;
using EducationPortal.Application.Parents.Queries.GetMyChildLeaveRequests;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// A linked parent sends a leave request for a child (EDP-65). The request is recorded on the child's campus and starts pending,
/// a child the parent is not linked to is refused, and the Parent communication module must be on.
/// </summary>
public class ParentPortalLeaveRequestTests : TestBase
{
    private static Task<Guid> ApplyAsync(Guid studentId, DateOnly startDate, DateOnly endDate, string reason = "Family wedding") =>
        TestApp.SendAsync<Guid>(new ApplyStudentLeaveCommand { StudentId = studentId, StartDate = startDate, EndDate = endDate, Reason = reason });

    [Test]
    public async Task ShouldRecordTheLeaveRequestOnTheChildsCampusAsPending()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave", "parent-leave.localhost", ParentFixtures.ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = setUp.AliId, CampusIds = [setUp.CampusId] });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await ApplyAsync(setUp.AliId, new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 12));

        var requests = await TestApp.SendAsync<IReadOnlyList<MyChildLeaveRequestDto>>(new GetMyChildLeaveRequestsQuery { StudentId = setUp.AliId });
        var request = requests.ShouldHaveSingleItem();
        request.StartDate.ShouldBe(new DateOnly(2027, 1, 10));
        request.EndDate.ShouldBe(new DateOnly(2027, 1, 12));
        request.Reason.ShouldBe("Family wedding");
        request.Status.ShouldBe(LeaveStatus.Pending);
    }

    /// <summary>
    /// Records an approval straight in the database, so a test reads a decided request without a staff account. The parent who
    /// sent the request stands in as the decider, which keeps the foreign key valid.
    /// </summary>
    private static async Task ApproveInDatabaseAsync(ParentSetup setUp, Guid leaveId, string remarks)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(setUp.School.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var leave = await context.StudentLeaveRequests.SingleAsync(r => r.PublicId == leaveId);
        leave.Approve(leave.RequestedByUserDetailsId, DateTimeOffset.UtcNow, remarks);
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldLetTheParentCancelTheirPendingLeaveRequest()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave Cancel", "parent-leave-cancel.localhost", ParentFixtures.ModulesWithParentCommunication);
        var leaveId = await ParentFixtures.ApplyLeaveForAliAsync(setUp);
        await TestApp.SendAsync(new CancelStudentLeaveCommand { LeaveRequestId = leaveId });

        var request = (await TestApp.SendAsync<IReadOnlyList<MyChildLeaveRequestDto>>(new GetMyChildLeaveRequestsQuery { StudentId = setUp.AliId })).ShouldHaveSingleItem();
        request.Status.ShouldBe(LeaveStatus.Cancelled);
        request.DecidedAt.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseCancellingALeaveRequestFromAnAccountThatIsNotItsRequester()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave Stranger", "parent-leave-stranger.localhost", ParentFixtures.ModulesWithParentCommunication);
        var leaveId = await ParentFixtures.ApplyLeaveForAliAsync(setUp);

        // A signed-in account with no parent or staff record of its own cannot withdraw another person's request.
        await TestApp.RunAsUserAsync(setUp.School.Id, "stranger@parent-leave-stranger.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new CancelStudentLeaveCommand { LeaveRequestId = leaveId }));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var request = (await TestApp.SendAsync<IReadOnlyList<MyChildLeaveRequestDto>>(new GetMyChildLeaveRequestsQuery { StudentId = setUp.AliId })).ShouldHaveSingleItem();
        request.Status.ShouldBe(LeaveStatus.Pending);
    }

    [Test]
    public async Task ShouldRefuseCancellingALeaveRequestThatTheStaffAlreadyDecided()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave Decided", "parent-leave-decided.localhost", ParentFixtures.ModulesWithParentCommunication);
        var leaveId = await ParentFixtures.ApplyLeaveForAliAsync(setUp);

        await ApproveInDatabaseAsync(setUp, leaveId, "Enjoy the trip");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CancelStudentLeaveCommand { LeaveRequestId = leaveId }))).Errors.ShouldContainKey("LeaveRequestId");

        var request = (await TestApp.SendAsync<IReadOnlyList<MyChildLeaveRequestDto>>(new GetMyChildLeaveRequestsQuery { StudentId = setUp.AliId })).ShouldHaveSingleItem();
        request.Status.ShouldBe(LeaveStatus.Approved);
        request.DecisionRemarks.ShouldBe("Enjoy the trip");
        request.DecidedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRefuseAnEndDateBeforeTheStartDay()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave Dates", "parent-leave-dates.localhost", ParentFixtures.ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        await Should.ThrowAsync<ValidationException>(() => ApplyAsync(setUp.AliId, new DateOnly(2027, 1, 12), new DateOnly(2027, 1, 10)));
    }

    [Test]
    public async Task ShouldRefuseALeaveRequestForAChildNotLinkedToTheParent()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave Unlinked", "parent-leave-unlinked.localhost", ParentFixtures.ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() => ApplyAsync(setUp.ZaraId, new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 10)));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<MyChildLeaveRequestDto>>(new GetMyChildLeaveRequestsQuery { StudentId = setUp.ZaraId }));
    }

    [Test]
    public async Task ShouldRefuseALeaveRequestForAChildWithNoCampus()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave No Campus", "parent-leave-no-campus.localhost", ParentFixtures.ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() => ApplyAsync(setUp.AliId, new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 10)));
    }

    [Test]
    public async Task ShouldRefuseALeaveRequestWhenParentCommunicationIsOff()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave Module Off", "parent-leave-module-off.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => ApplyAsync(setUp.AliId, new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 10)));
    }
}
