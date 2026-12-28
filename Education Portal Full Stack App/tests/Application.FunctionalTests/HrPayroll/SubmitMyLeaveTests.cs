using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Users;
using EducationPortal.Application.HrPayroll.Commands.SubmitMyLeave;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetMyLeaveApplications;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// A staff member asks for their own leave (EDP-18, Self-Service). The staff member comes from the signed-in account, so one
/// teacher can never request leave for another, and an account with no linked staff record is refused.
/// </summary>
public class SubmitMyLeaveTests : TestBase
{
    private static string Password => TestApp.AdministratorPassword;

    private static DateTime Today => DateTime.UtcNow.Date;

    [Test]
    public async Task ShouldRecordPendingLeaveForTheSignedInTeacher()
    {
        var school = await TestApp.AddSchoolAsync("My Leave Request", "my-leave-request.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@my-leave-request.localhost", Password, [Roles.Administrator]);
        var teacher = await PersonAccountFixtures.AddPersonAsync(school.Id, "Sana", "+923001230200");
        await StaffRecordLookup.AssignToMainCampusAsync(school.Id, teacher);
        await TestApp.RunAsUserAsync(school.Id, "sana@my-leave-request.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("sana@my-leave-request.localhost", teacher);

        await TestApp.SendAsync<Guid>(new SubmitMyLeaveCommand { Type = LeaveType.Annual, StartDate = Today.AddDays(40), EndDate = Today.AddDays(41), Reason = "Family wedding." });

        var mine = await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetMyLeaveApplicationsQuery());
        var request = mine.ShouldHaveSingleItem();
        request.Status.ShouldBe(LeaveStatus.Pending);
        request.Type.ShouldBe(LeaveType.Annual);
        request.Reason.ShouldBe("Family wedding.");
        request.StartDate.ShouldBe(DateOnly.FromDateTime(Today.AddDays(40)));
    }

    [Test]
    public async Task ShouldRefuseLeaveThatOverlapsAnotherRequestOfTheSameTeacher()
    {
        var school = await TestApp.AddSchoolAsync("My Leave Overlap", "my-leave-overlap.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@my-leave-overlap.localhost", Password, [Roles.Administrator]);
        var teacher = await PersonAccountFixtures.AddPersonAsync(school.Id, "Omar", "+923001230201");
        await StaffRecordLookup.AssignToMainCampusAsync(school.Id, teacher);
        await TestApp.RunAsUserAsync(school.Id, "omar@my-leave-overlap.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("omar@my-leave-overlap.localhost", teacher);

        await TestApp.SendAsync<Guid>(new SubmitMyLeaveCommand { Type = LeaveType.Sick, StartDate = Today.AddDays(50), EndDate = Today.AddDays(52), Reason = "Flu." });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new SubmitMyLeaveCommand { Type = LeaveType.Annual, StartDate = Today.AddDays(51), EndDate = Today.AddDays(53), Reason = "Trip." }));
    }

    [Test]
    public async Task ShouldRefuseLeaveWhenTheAccountHasNoStaffRecord()
    {
        var school = await TestApp.AddSchoolAsync("My Leave Unlinked", "my-leave-unlinked.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@my-leave-unlinked.localhost", Password, [Roles.Administrator]);
        await TestApp.RunAsUserAsync(school.Id, "unlinked@my-leave-unlinked.localhost", Password, []);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new SubmitMyLeaveCommand { Type = LeaveType.Annual, StartDate = Today.AddDays(60), EndDate = Today.AddDays(61), Reason = "Rest." }));
    }
}
