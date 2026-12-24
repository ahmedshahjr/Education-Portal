using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Communication.Commands.SendBroadcast;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Parents.Queries.GetMyNotices;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// A parent reads the school notices (broadcasts) that were sent to their account (EDP-65, T-011). The Parent communication
/// module must be on.
/// </summary>
public class ParentNoticesTests : TestBase
{
    private static readonly ModuleCode[] ModulesWithParentCommunication =
    [
        ModuleCode.Lms, ModuleCode.Attendance, ModuleCode.Exams, ModuleCode.Timetable, ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.ParentCommunication,
    ];

    [Test]
    public async Task ShouldShowTheParentTheSchoolBroadcastSentToTheirAccount()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Notices", "parent-notices.localhost", ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new SendBroadcastCommand { Title = "Sports day", Body = "Friday at nine", Audience = EventAudience.All });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var notices = await TestApp.SendAsync<IReadOnlyList<MyNoticeDto>>(new GetMyNoticesQuery());

        var notice = notices.ShouldHaveSingleItem();
        notice.Title.ShouldBe("Sports day");
        notice.Body.ShouldNotBeNull().ShouldContain("Friday at nine");
    }

    [Test]
    public async Task ShouldShowNoNoticesWhenNoBroadcastWasSent()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Notices Empty", "parent-notices-empty.localhost", ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        var notices = await TestApp.SendAsync<IReadOnlyList<MyNoticeDto>>(new GetMyNoticesQuery());

        notices.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheNoticesWhenParentCommunicationIsOff()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Notices Module Off", "parent-notices-module-off.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<MyNoticeDto>>(new GetMyNoticesQuery()));
    }
}
