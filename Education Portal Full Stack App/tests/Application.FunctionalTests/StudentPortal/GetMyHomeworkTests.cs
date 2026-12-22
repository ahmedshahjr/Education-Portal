using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.StudentPortal.Commands.SubmitMyHomework;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomework;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentPortal;

/// <summary>
/// A student's homework (EDP-64). A student sees the assignments of the classes they are enrolled in, never another class's, and a
/// school without the LMS module refuses the request.
/// </summary>
public class GetMyHomeworkTests : TestBase
{
    private static readonly DateTimeOffset Published = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    private sealed record Setup(EntityIds School, Guid EnrolledCourseId, Guid OtherCourseId, Guid CampusId, Guid Ali, string SubmitterId, IReadOnlyDictionary<Guid, string> StudentAccounts);

    [Test]
    public async Task ShouldShowTheStudentOnlyTheHomeworkOfTheirOwnClass()
    {
        var setUp = await SetUpAsync("Homework Mine", "homework-mine.localhost");
        await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        await TestApp.SendAsync<Guid>(Publish(setUp.OtherCourseId, setUp.CampusId, "Other class essay", Published.AddDays(1)));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        var mine = await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery());

        var item = mine.ShouldHaveSingleItem();
        item.Title.ShouldBe("Fractions worksheet");
        item.CourseId.ShouldBe(setUp.EnrolledCourseId);
        item.CourseName.ShouldBe("Math");
        item.DueAt.ShouldBe(Published.AddDays(3));
    }

    [Test]
    public async Task ShouldRefuseTheHomeworkWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Homework No Module", "homework-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery()));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    [Test]
    public async Task ShouldRecordTheStudentsHandInAndShowItInTheList()
    {
        var setUp = await SetUpAsync("Homework Hand In", "homework-hand-in.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = assignmentId });

        var item = (await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery())).ShouldHaveSingleItem();
        item.SubmittedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldKeepTheFirstHandInTimeWhenTheStudentMarksItAgain()
    {
        var setUp = await SetUpAsync("Homework Hand In Again", "homework-hand-in-again.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = assignmentId });
        var first = (await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery())).ShouldHaveSingleItem().SubmittedAt;

        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = assignmentId });

        var again = (await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery())).ShouldHaveSingleItem().SubmittedAt;
        again.ShouldBe(first);
    }

    [Test]
    public async Task ShouldRefuseAHandInForHomeworkOfAnotherClass()
    {
        var setUp = await SetUpAsync("Homework Other Class", "homework-other-class.localhost");
        var otherAssignment = await TestApp.SendAsync<Guid>(Publish(setUp.OtherCourseId, setUp.CampusId, "Other class essay", Published.AddDays(1)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = otherAssignment }));
    }

    [Test]
    public async Task ShouldRefuseAHandInWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Homework Hand In No Module", "homework-hand-in-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = Guid.NewGuid() }));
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

    /// <summary>A school with two classes, each with its course, and Ali enrolled in the first class only.</summary>
    private static async Task<Setup> SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Lms, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);

        var enrolledOffering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(enrolledOffering);
        var otherOffering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class2, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(otherOffering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var enrolledCourse = Course.Create(school.Id, enrolledOffering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(enrolledCourse);
        var otherCourse = Course.Create(school.Id, otherOffering.Id, "English", teacher.Id, campusId);
        await TestApp.AddAsync(otherCourse);

        var submitterId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);

        var ali = await StudentPortalFixtures.AdmitAndEnrolAsync("Ali", enrolledOffering.PublicId);
        var accounts = new Dictionary<Guid, string>
        {
            [ali] = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "ali", ali),
        };

        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);
        return new Setup(school, enrolledCourse.PublicId, otherCourse.PublicId, await StudentPortalFixtures.CampusPublicIdAsync(school.Id), ali, submitterId, accounts);
    }
}
