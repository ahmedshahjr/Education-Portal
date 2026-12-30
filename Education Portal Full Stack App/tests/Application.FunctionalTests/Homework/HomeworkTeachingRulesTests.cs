using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Homework.Commands.UpdateAssignment;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Homework.Queries.GetAssignments;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Homework;

/// <summary>
/// The teacher-to-section rule for homework (EDP-61, EDP-30, EDP-33): a teacher publishes and edits homework only for a class they
/// are assigned to a section of. Covers the refusal before the assignment, the allowed case after it, and an edit refused the same way.
/// </summary>
public class HomeworkTeachingRulesTests : TestBase
{
    private static readonly DateTimeOffset Published = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task ShouldRefusePublishingToAClassTheTeacherIsNotAssignedTo()
    {
        var setUp = await SetUpTeacherAsync("Teaching Refused", "teaching-refused.localhost");

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(PublishCommand(setUp, Published.AddDays(3))));
    }

    [Test]
    public async Task ShouldAllowPublishingOnceTheTeacherIsAssignedToASectionOfTheClass()
    {
        var setUp = await SetUpTeacherAsync("Teaching Allowed", "teaching-allowed.localhost");
        await AssignTeacherToSectionAsync(setUp);

        var id = await TestApp.SendAsync<Guid>(PublishCommand(setUp, Published.AddDays(3)));

        id.ShouldNotBe(Guid.Empty);
    }

    [Test]
    public async Task ShouldAllowPublishingByASubstituteWhoCoversTheCourseToday()
    {
        var setUp = await SetUpTeacherAsync("Substitute Today", "substitute-today.localhost");
        var substituteId = await SignInSubstituteAsync(setUp, "substitute-today.localhost");
        await CoverCourseAsync(setUp, substituteId, await TodayInSchoolAsync(setUp.School.Id));

        var id = await TestApp.SendAsync<Guid>(PublishCommand(setUp, Published.AddDays(3)));

        id.ShouldNotBe(Guid.Empty);
    }

    [Test]
    public async Task ShouldListTheHomeworkOfACourseForASubstituteWhoCoversItToday()
    {
        var setUp = await SetUpTeacherAsync("Substitute Lists", "substitute-lists.localhost");
        var substituteId = await SignInSubstituteAsync(setUp, "substitute-lists.localhost");
        await CoverCourseAsync(setUp, substituteId, await TodayInSchoolAsync(setUp.School.Id));
        var id = await TestApp.SendAsync<Guid>(PublishCommand(setUp, Published.AddDays(3)));

        var listed = await TestApp.SendAsync<IReadOnlyList<AssignmentDto>>(new GetAssignmentsQuery { CourseId = setUp.CourseId });

        listed.ShouldContain(a => a.Id == id);
    }

    [Test]
    public async Task ShouldRefuseListingTheHomeworkOfACourseForASubstituteOnAnotherDay()
    {
        var setUp = await SetUpTeacherAsync("Substitute Lists Other", "substitute-lists-other.localhost");
        var substituteId = await SignInSubstituteAsync(setUp, "substitute-lists-other.localhost");
        await CoverCourseAsync(setUp, substituteId, (await TodayInSchoolAsync(setUp.School.Id)).AddDays(-1));

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<AssignmentDto>>(new GetAssignmentsQuery { CourseId = setUp.CourseId }));
    }

    [Test]
    public async Task ShouldListOnlyTheTeachersOwnCoursesWhenNoCourseIsChosen()
    {
        var setUp = await SetUpTeacherAsync("All Courses Own", "all-courses-own.localhost");
        await AssignTeacherToSectionAsync(setUp);
        var mine = await TestApp.SendAsync<Guid>(PublishCommand(setUp, Published.AddDays(3)));
        await SignInSubstituteAsync(setUp, "all-courses-own.localhost");

        var listed = await TestApp.SendAsync<IReadOnlyList<AssignmentDto>>(new GetAssignmentsQuery());

        // The second teacher teaches no course and covers none, so the first teacher's homework is not in the list.
        listed.ShouldNotContain(a => a.Id == mine);
        listed.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldListTheCoveredCoursesOfASubstituteWhenNoCourseIsChosen()
    {
        var setUp = await SetUpTeacherAsync("All Courses Cover", "all-courses-cover.localhost");
        var substituteId = await SignInSubstituteAsync(setUp, "all-courses-cover.localhost");
        await CoverCourseAsync(setUp, substituteId, await TodayInSchoolAsync(setUp.School.Id));
        var id = await TestApp.SendAsync<Guid>(PublishCommand(setUp, Published.AddDays(3)));

        var listed = await TestApp.SendAsync<IReadOnlyList<AssignmentDto>>(new GetAssignmentsQuery());

        listed.ShouldHaveSingleItem().Id.ShouldBe(id);
    }

    [Test]
    public async Task ShouldRefuseAPublishByASubstituteOnAnotherDay()
    {
        var setUp = await SetUpTeacherAsync("Substitute Other Day", "substitute-other-day.localhost");
        var substituteId = await SignInSubstituteAsync(setUp, "substitute-other-day.localhost");
        await CoverCourseAsync(setUp, substituteId, (await TodayInSchoolAsync(setUp.School.Id)).AddDays(-1));

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(PublishCommand(setUp, Published.AddDays(3))));
    }

    [Test]
    public async Task ShouldRefuseAnEditByATeacherNotAssignedToTheClass()
    {
        var setUp = await SetUpTeacherAsync("Teaching Edit", "teaching-edit.localhost");
        await AssignTeacherToSectionAsync(setUp);
        var id = await TestApp.SendAsync<Guid>(PublishCommand(setUp, Published.AddDays(3)));
        await RemoveSectionAssignmentsAsync(setUp.School.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new UpdateAssignmentCommand
        {
            AssignmentId = id,
            Title = "Changed",
            DueAt = Published.AddDays(4),
        }));
    }

    private static PublishAssignmentCommand PublishCommand(TeacherSetUp setUp, DateTimeOffset dueAt) => new()
    {
        CourseId = setUp.CourseId,
        CampusId = setUp.CampusPublicId,
        Title = "Fractions worksheet",
        Instructions = "Solve questions 1 to 10.",
        PublishedAt = Published,
        DueAt = dueAt,
        SubmissionMode = AssignmentSubmissionMode.DigitalUpload,
    };

    /// <summary>A school with a class and a course taught by a teacher who signs in without the administrator claim.</summary>
    private static async Task<TeacherSetUp> SetUpTeacherAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Lms, ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var course = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(course);

        var userId = await TestApp.RunAsUserAsync(school.Id, $"sara@{domain}", TestApp.AdministratorPassword, []);
        await GrantTeacherLmsAsync(school.Id, userId, teacher.Id, campusId);
        TestApp.RunAsExistingUser(school.Id, userId, []);

        return new TeacherSetUp(school, course.PublicId, await CampusPublicIdAsync(school.Id), offering.Id, campusId, teacher.Id, course.Id);
    }

    /// <summary>Signs in a second teacher with the Lms rights, who will cover the course's lesson. Returns the person's id.</summary>
    private static async Task<int> SignInSubstituteAsync(TeacherSetUp setUp, string domain)
    {
        TestApp.UseTenant(setUp.School.Id);
        var substitute = UserDetails.Create(setUp.School.Id, "Nadia", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(substitute);
        var userId = await TestApp.RunAsUserAsync(setUp.School.Id, $"nadia@{domain}", TestApp.AdministratorPassword, []);
        await GrantTeacherLmsAsync(setUp.School.Id, userId, substitute.Id, setUp.CampusId);
        TestApp.RunAsExistingUser(setUp.School.Id, userId, []);
        return substitute.Id;
    }

    /// <summary>Today in the school's country time zone, the day the substitute access is checked against.</summary>
    private static async Task<DateOnly> TodayInSchoolAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var timeZoneId = await context.Schools.Where(s => s.Id == schoolId)
            .Join(context.Countries, s => s.CountryId, c => c.Id, (s, c) => c.TimeZoneId)
            .SingleOrDefaultAsync();
        return DataLockRules.TodayIn(TimeProvider.System, timeZoneId);
    }

    /// <summary>Makes a teacher the substitute for an absent teacher in one of the course's timetable slots on the given day.</summary>
    private static async Task CoverCourseAsync(TeacherSetUp setUp, int substituteId, DateOnly date)
    {
        TestApp.UseTenant(setUp.School.Id);
        var absent = UserDetails.Create(setUp.School.Id, "Omar", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(absent);
        var slot = TimetableSlot.Create(setUp.School.Id, setUp.CourseInternalId, setUp.CampusId, Weekday.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), null);
        await TestApp.AddAsync(slot);
        await TestApp.AddAsync(SubstituteAssignment.Assign(setUp.School.Id, setUp.CampusId, slot.Id, date, absent.Id, substituteId));
    }

    /// <summary>Makes the teacher assigned to one section of the course's class.</summary>
    private static async Task AssignTeacherToSectionAsync(TeacherSetUp setUp)
    {
        TestApp.UseTenant(setUp.School.Id);
        var section = Section.Create(setUp.School.Id, setUp.CampusId, setUp.OfferingId, "A");
        await TestApp.AddAsync(section);
        await TestApp.AddAsync(TeacherSectionAssignment.Create(setUp.School.Id, section.Id, setUp.TeacherId));
    }

    private static async Task RemoveSectionAssignmentsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.TeacherSectionAssignments.RemoveRange(await context.TeacherSectionAssignments.ToListAsync());
        await context.SaveChangesAsync();
    }

    /// <summary>Gives the account the Lms rights on every campus and makes it the person of the teacher.</summary>
    private static async Task GrantTeacherLmsAsync(int schoolId, string userId, int personId, int campusId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, $"Teacher with Lms {personId}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Lms);
        var campus = await context.Campuses.SingleAsync(c => c.Id == campusId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, true, true, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        context.UserCampuses.Add(UserCampus.Create(schoolId, personId, campusId));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = personId;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> CampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId).Select(c => c.PublicId).FirstAsync();
    }

    private sealed record TeacherSetUp(EntityIds School, Guid CourseId, Guid CampusPublicId, int OfferingId, int CampusId, int TeacherId, int CourseInternalId);
}
