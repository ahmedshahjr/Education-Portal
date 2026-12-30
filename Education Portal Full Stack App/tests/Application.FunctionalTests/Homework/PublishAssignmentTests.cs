using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Homework.Commands.UpdateAssignment;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Homework.Queries.GetAssignments;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Homework;

/// <summary>
/// Publishing and listing assignments (EDP-61, slice 1). Covers the valid case, a due time before the publish time, a course of
/// another school, and a school without the LMS module.
/// </summary>
public class PublishAssignmentTests : TestBase
{
    private static readonly DateTimeOffset Published = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task ShouldPublishTheAssignmentAndListItForTheCourse()
    {
        var setUp = await SetUpCourseAsync("Homework One", "homework-one.localhost");

        var id = await TestApp.SendAsync<Guid>(PublishCommand(setUp, dueAt: Published.AddDays(3)));

        var list = await TestApp.SendAsync<IReadOnlyList<AssignmentDto>>(new GetAssignmentsQuery { CourseId = setUp.CourseId });
        var published = list.ShouldHaveSingleItem();
        published.Id.ShouldBe(id);
        published.Title.ShouldBe("Fractions worksheet");
        published.Instructions.ShouldBe("Solve questions 1 to 10.");
        published.SubmissionMode.ShouldBe(AssignmentSubmissionMode.DigitalUpload);
        published.DueAt.ShouldBe(Published.AddDays(3));
        published.CourseName.ShouldBe("Math");
        published.ClassLevel.ShouldBe("Class1");
        published.SectionNames.ShouldBe("");
        published.CampusName.ShouldBe(Campus.MainName);
        published.TeacherName.ShouldBe("Sara Teacher");
    }

    [Test]
    public async Task ShouldListEveryCourseOfTheSchoolToItsAdministratorAndNoneOfAnotherSchool()
    {
        var mine = await SetUpCourseAsync("Homework All Mine", "homework-all-mine.localhost");
        var theirs = await SetUpCourseAsync("Homework All Theirs", "homework-all-theirs.localhost");
        var theirId = await TestApp.SendAsync<Guid>(PublishCommand(theirs, dueAt: Published.AddDays(3)));
        await TestApp.RunAsUserAsync(mine.School.Id, "all-mine@homework-all-mine.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(mine.School.Id);
        var mineId = await TestApp.SendAsync<Guid>(PublishCommand(mine, dueAt: Published.AddDays(3)));

        var listed = await TestApp.SendAsync<IReadOnlyList<AssignmentDto>>(new GetAssignmentsQuery());

        var row = listed.ShouldHaveSingleItem();
        row.Id.ShouldBe(mineId);
        row.Id.ShouldNotBe(theirId);
        row.CourseId.ShouldBe(mine.CourseId);
        row.CourseName.ShouldBe("Math");
    }

    [Test]
    public async Task ShouldRefuseADueTimeBeforeThePublishTime()
    {
        var setUp = await SetUpCourseAsync("Homework Due", "homework-due.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(PublishCommand(setUp, dueAt: Published.AddMinutes(-1))));
    }

    [Test]
    public async Task ShouldRefuseACourseOfAnotherSchool()
    {
        var mine = await SetUpCourseAsync("Homework Mine", "homework-mine.localhost");
        var theirs = await SetUpCourseAsync("Homework Theirs", "homework-theirs.localhost");
        TestApp.UseTenant(mine.School.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(PublishCommand(theirs, dueAt: Published.AddDays(1))));
    }

    [Test]
    public async Task ShouldRefuseWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpCourseAsync("Homework No Module", "homework-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<Guid>(PublishCommand(setUp, dueAt: Published.AddDays(1))));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    [Test]
    public async Task ShouldEditTheTitleInstructionsAndDueTimeOfAnAssignment()
    {
        var setUp = await SetUpCourseAsync("Homework Edit", "homework-edit.localhost");
        var id = await TestApp.SendAsync<Guid>(PublishCommand(setUp, dueAt: Published.AddDays(3)));

        await TestApp.SendAsync(new UpdateAssignmentCommand
        {
            AssignmentId = id,
            Title = "Fractions worksheet, part 2",
            Instructions = "Solve questions 11 to 20.",
            DueAt = Published.AddDays(5),
        });

        var published = (await TestApp.SendAsync<IReadOnlyList<AssignmentDto>>(new GetAssignmentsQuery { CourseId = setUp.CourseId })).ShouldHaveSingleItem();
        published.Title.ShouldBe("Fractions worksheet, part 2");
        published.Instructions.ShouldBe("Solve questions 11 to 20.");
        published.DueAt.ShouldBe(Published.AddDays(5));
        published.PublishedAt.ShouldBe(Published);
    }

    [Test]
    public async Task ShouldRefuseAnEditWhoseDueTimeIsBeforeThePublishTime()
    {
        var setUp = await SetUpCourseAsync("Homework Edit Due", "homework-edit-due.localhost");
        var id = await TestApp.SendAsync<Guid>(PublishCommand(setUp, dueAt: Published.AddDays(3)));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UpdateAssignmentCommand
        {
            AssignmentId = id,
            Title = "Fractions worksheet",
            DueAt = Published.AddMinutes(-1),
        }));
    }

    [Test]
    public async Task ShouldRefuseAnEditOfAnAssignmentOfAnotherSchool()
    {
        var mine = await SetUpCourseAsync("Homework Edit Mine", "homework-edit-mine.localhost");
        var theirs = await SetUpCourseAsync("Homework Edit Theirs", "homework-edit-theirs.localhost");
        var theirId = await TestApp.SendAsync<Guid>(PublishCommand(theirs, dueAt: Published.AddDays(3)));
        TestApp.UseTenant(mine.School.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new UpdateAssignmentCommand
        {
            AssignmentId = theirId,
            Title = "Changed",
            DueAt = Published.AddDays(4),
        }));
    }

    [Test]
    public async Task ShouldRefuseAnEditWhenTheLmsModuleIsOff()
    {
        await SetUpCourseAsync("Homework Edit Off", "homework-edit-off.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new UpdateAssignmentCommand
        {
            AssignmentId = Guid.NewGuid(),
            Title = "Changed",
            DueAt = Published.AddDays(4),
        }));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    [Test]
    public async Task ShouldQueueAnInAppAlertForEachStudentAccountOfTheClassWhenPublished()
    {
        var setUp = await SetUpCourseAsync("Homework Alert", "homework-alert.localhost");
        var student = await TestApp.SendAsync<Guid>(StudentAdmission("Ali", "Khan"));
        var offeringId = await ClassOfferingPublicIdAsync(setUp.School.Id);
        await TestApp.SendAsync(new EnrolStudentCommand { StudentId = student, ClassOfferingId = offeringId });
        var accountId = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "homework-alert.localhost", "ali", student);
        await TestApp.RunAsUserAsync(setUp.School.Id, "publisher@homework-alert.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        var id = await TestApp.SendAsync<Guid>(PublishCommand(setUp, dueAt: Published.AddDays(3)));

        var message = (await OutboxMessagesForAsync(setUp.School.Id, id)).ShouldHaveSingleItem();
        message.RecipientAccountId.ShouldBe(accountId);
        message.Channel.ShouldBe(OutboxChannel.InApp);
        message.Subject.ShouldNotBeNull().ShouldContain("Fractions worksheet");
        message.Body.ShouldNotBeNull().ShouldContain("Fractions worksheet");
        message.Body.ShouldNotBeNull().ShouldNotContain("Ali");
    }

    [Test]
    public async Task ShouldAlertOnlyTheGuardiansWhoReceiveAcademicNotices()
    {
        var setUp = await SetUpCourseAsync("Homework Guardians", "homework-guardians.localhost");
        var student = await TestApp.SendAsync<Guid>(StudentAdmission("Ali", "Khan"));
        await TestApp.SendAsync(new EnrolStudentCommand { StudentId = student, ClassOfferingId = await ClassOfferingPublicIdAsync(setUp.School.Id) });
        var notifiedParent = await LinkGuardianAsync(student, "Hina", receivesAcademicNotices: true);
        var silentParent = await LinkGuardianAsync(student, "Sana", receivesAcademicNotices: false);
        var notified = await GuardianAccountAsync(setUp.School.Id, notifiedParent, "hina@homework-guardians.localhost");
        var silent = await GuardianAccountAsync(setUp.School.Id, silentParent, "sana@homework-guardians.localhost");

        var id = await TestApp.SendAsync<Guid>(PublishCommand(setUp, dueAt: Published.AddDays(3)));

        var recipients = (await OutboxMessagesForAsync(setUp.School.Id, id)).Select(m => m.RecipientAccountId).ToList();
        recipients.ShouldContain(notified);
        recipients.ShouldNotContain(silent);
    }

    private static async Task<Guid> LinkGuardianAsync(Guid student, string firstName, bool receivesAcademicNotices)
    {
        var parent = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = "Khan", UserType = UserType.Parent, Phone = "+15555550199" });
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = parent, StudentId = student });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand { ParentId = parent, StudentId = student, HasLegalCustody = true, ReceivesAcademicNotices = receivesAcademicNotices });
        return parent;
    }

    private static async Task<string> GuardianAccountAsync(int schoolId, Guid parentPublicId, string email)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var internalId = await context.UserDetails.Where(u => u.PublicId == parentPublicId).Select(u => u.Id).SingleAsync();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var (result, userId) = await identity.CreatePersonAccountAsync(schoolId, internalId, email, TestApp.AdministratorPassword);
        result.Succeeded.ShouldBeTrue();
        return userId;
    }

    private static async Task<Guid> ClassOfferingPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.ClassOfferings.Where(o => o.SchoolId == schoolId).Select(o => o.PublicId).FirstAsync();
    }

    private static async Task<List<OutboxMessage>> OutboxMessagesForAsync(int schoolId, Guid assignmentId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.OutboxMessages.Where(m => m.SchoolId == schoolId && m.SourceKey == $"homework:{assignmentId:N}").ToListAsync();
    }

    private static CreateStudentAdmissionCommand StudentAdmission(string firstName, string lastName) => new()
    {
        FirstName = firstName,
        LastName = lastName,
        DateOfBirth = new DateOnly(2015, 4, 1),
        Gender = Gender.Female,
        FatherName = "Test Father",
        Nationality = "Pakistani",
        Address = "1 Test Road",
        City = "Lahore",
        ClassApplied = "Class 1",
        GuardianPhone = "+15555550100",
        AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
    };

    private static PublishAssignmentCommand PublishCommand(CourseSetUp setUp, DateTimeOffset dueAt) => new()
    {
        CourseId = setUp.CourseId,
        CampusId = setUp.CampusId,
        Title = "Fractions worksheet",
        Instructions = "Solve questions 1 to 10.",
        PublishedAt = Published,
        DueAt = dueAt,
        SubmissionMode = AssignmentSubmissionMode.DigitalUpload,
    };

    /// <summary>A school with a course, its teacher and the main campus, with the LMS module on unless the test turns it off.</summary>
    private sealed record CourseSetUp(EntityIds School, Guid CourseId, Guid CampusId);

    private static async Task<CourseSetUp> SetUpCourseAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Lms, ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);

        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var course = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(course);

        return new CourseSetUp(school, course.PublicId, await CampusPublicIdAsync(school.Id));
    }

    private static async Task<Guid> CampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId).Select(c => c.PublicId).FirstAsync();
    }
}
