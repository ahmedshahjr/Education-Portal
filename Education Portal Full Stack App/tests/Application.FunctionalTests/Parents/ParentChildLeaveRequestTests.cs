using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Parents.Commands.ApplyStudentLeave;
using EducationPortal.Application.Parents.Queries.GetMyChildLeaveRequests;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// A linked parent sends a leave request for a child (EDP-65). The request is recorded on the child's campus and starts pending,
/// a child the parent is not linked to is refused, and the Parent communication module must be on.
/// </summary>
public class ParentChildLeaveRequestTests : TestBase
{
    private static readonly ModuleCode[] ModulesWithParentCommunication =
    [
        ModuleCode.Lms, ModuleCode.Attendance, ModuleCode.Exams, ModuleCode.Timetable, ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.ParentCommunication,
    ];

    private static Task<Guid> ApplyAsync(Guid studentId, DateOnly startDate, DateOnly endDate, string reason = "Family wedding") =>
        TestApp.SendAsync<Guid>(new ApplyStudentLeaveCommand { StudentId = studentId, StartDate = startDate, EndDate = endDate, Reason = reason });

    [Test]
    public async Task ShouldRecordTheLeaveRequestOnTheChildsCampusAsPending()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave", "parent-leave.localhost", ModulesWithParentCommunication);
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

    [Test]
    public async Task ShouldRefuseAnEndDateBeforeTheStartDay()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave Dates", "parent-leave-dates.localhost", ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        await Should.ThrowAsync<ValidationException>(() => ApplyAsync(setUp.AliId, new DateOnly(2027, 1, 12), new DateOnly(2027, 1, 10)));
    }

    [Test]
    public async Task ShouldRefuseALeaveRequestForAChildNotLinkedToTheParent()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave Unlinked", "parent-leave-unlinked.localhost", ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() => ApplyAsync(setUp.ZaraId, new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 10)));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<MyChildLeaveRequestDto>>(new GetMyChildLeaveRequestsQuery { StudentId = setUp.ZaraId }));
    }

    [Test]
    public async Task ShouldRefuseALeaveRequestForAChildWithNoCampus()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave No Campus", "parent-leave-no-campus.localhost", ModulesWithParentCommunication);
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
