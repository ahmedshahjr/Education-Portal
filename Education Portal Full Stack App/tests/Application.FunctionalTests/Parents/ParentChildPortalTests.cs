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

    private sealed record Setup(EntityIds School, string ParentAccountId, Guid ParentPublicId, Guid AliId, Guid ZaraId, Guid MathCourseId, Guid CampusId, string SubmitterId);

    [Test]
    public async Task ShouldShowTheParentTheHomeworkOfTheLinkedChildsClassOnly()
    {
        var setUp = await SetUpAsync("Parent Homework", "parent-homework.localhost");
        await TestApp.SendAsync<Guid>(Publish(setUp.MathCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var homework = await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.AliId });

        homework.ShouldHaveSingleItem().Title.ShouldBe("Fractions worksheet");
    }

    [Test]
    public async Task ShouldRefuseTheHomeworkOfAChildNotLinkedToTheParent()
    {
        var setUp = await SetUpAsync("Parent Unlinked", "parent-unlinked.localhost");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.ZaraId }));
    }

    [Test]
    public async Task ShouldRefuseAChildWhoseParentNoLongerReceivesAcademicNotices()
    {
        var setUp = await SetUpAsync("Parent Notices Off", "parent-notices-off.localhost");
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
            TestApp.SendAsync<IReadOnlyList<MyCourseAttendanceDto>>(new GetMyChildAttendanceQuery { StudentId = setUp.AliId }));
    }

    [Test]
    public async Task ShouldShowAnEmptyAttendanceListWhenNoRegisterIsSaved()
    {
        var setUp = await SetUpAsync("Parent Attendance", "parent-attendance.localhost");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var attendance = await TestApp.SendAsync<IReadOnlyList<MyCourseAttendanceDto>>(new GetMyChildAttendanceQuery { StudentId = setUp.AliId });

        attendance.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheHomeworkWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Parent Lms Off", "parent-lms-off.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Attendance]);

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

    /// <summary>
    /// A school with one class, a course, a parent linked (with academic notices) to Ali who is enrolled in the class, and
    /// Zara who is enrolled in no class and linked to no one.
    /// </summary>
    private static async Task<Setup> SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Lms, ModuleCode.Attendance, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);

        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var math = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(math);

        var submitterId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);

        var ali = await StudentPortalFixtures.AdmitAndEnrolAsync("Ali", offering.PublicId);
        var zara = await StudentPortalFixtures.AdmitAndEnrolAsync("Zara", offering.PublicId);
        var parent = UserDetails.Create(school.Id, "Hina", null, "Parent", UserType.Parent, null);
        await TestApp.AddAsync(parent);
        var parentPublicId = parent.PublicId;

        await TestApp.SendAsync(new LinkStudentCommand { ParentId = parentPublicId, StudentId = ali });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = parentPublicId,
            StudentId = ali,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = true,
            ReceivesFinancialNotices = true,
        });

        var parentAccountId = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "hina", parentPublicId);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);
        return new Setup(school, parentAccountId, parentPublicId, ali, zara, math.PublicId, await StudentPortalFixtures.CampusPublicIdAsync(school.Id), submitterId);
    }
}
