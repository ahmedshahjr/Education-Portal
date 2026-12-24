using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.Parents.Queries.GetMyChildAttendance;
using EducationPortal.Application.Parents.Queries.GetMyChildHomework;
using EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceSummary;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomework;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// A parent's view of one linked child (EDP-65). A parent reads a child's homework and attendance only when linked to that child
/// with academic notices on (SEC-AUTHZ-04). Another child, an unlinked child and a module that is off are all refused.
/// </summary>
public class ParentChildPortalTests : TestBase
{
    private static readonly DateTimeOffset Published = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task ShouldShowTheParentTheHomeworkOfTheLinkedChildsClassOnly()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Homework", "parent-homework.localhost");
        await TestApp.SendAsync<Guid>(Publish(setUp.MathCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var homework = await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.AliId });

        homework.ShouldHaveSingleItem().Title.ShouldBe("Fractions worksheet");
    }

    [Test]
    public async Task ShouldRefuseTheHomeworkOfAChildNotLinkedToTheParent()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Unlinked", "parent-unlinked.localhost");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.ZaraId }));
    }

    [Test]
    public async Task ShouldRefuseAChildWhoseParentNoLongerReceivesAcademicNotices()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Notices Off", "parent-notices-off.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = setUp.ParentPublicId,
            StudentId = setUp.AliId,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = false,
            ReceivesFinancialNotices = true,
        });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.AliId }));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<MySectionAttendanceDto>>(new GetMyChildAttendanceQuery { StudentId = setUp.AliId }));
    }

    [Test]
    public async Task ShouldShowAnEmptyAttendanceListWhenNoRegisterIsSaved()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Attendance", "parent-attendance.localhost");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var attendance = await TestApp.SendAsync<IReadOnlyList<MySectionAttendanceDto>>(new GetMyChildAttendanceQuery { StudentId = setUp.AliId });

        attendance.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheHomeworkWhenTheLmsModuleIsOff()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Lms Off", "parent-lms-off.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Attendance]);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.AliId }));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    private static PublishAssignmentCommand Publish(Guid courseId, Guid campusId, string title, DateTimeOffset dueAt) => new()
    {
        CourseId = courseId,
        CampusId = campusId,
        Title = title,
        Instructions = "Solve the questions.",
        PublishedAt = Published,
        DueAt = dueAt,
        SubmissionMode = AssignmentSubmissionMode.DigitalUpload,
    };

}
