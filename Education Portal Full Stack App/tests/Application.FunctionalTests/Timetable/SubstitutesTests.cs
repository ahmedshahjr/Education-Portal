using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Timetable.Commands.AssignSubstitute;
using EducationPortal.Application.Timetable.Commands.CancelSubstitute;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Application.Timetable.Queries.GetSubstituteCandidates;
using EducationPortal.Application.Timetable.Queries.GetSubstitutionPeriods;
using EducationPortal.Application.Timetable.Substitutes;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Timetable;

/// <summary>
/// Substitute teaching (EDP-60): a lesson of a teacher on approved leave is uncovered until an eligible, free teacher covers
/// it for that date. Each use case is tested for the valid case, the refused cases and the denial cases (another school, a
/// user with no campus, the Timetable module off).
/// </summary>
public class SubstitutesTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static DateOnly NextMonday()
    {
        var days = ((int)DayOfWeek.Monday - (int)Today.DayOfWeek + 7) % 7;
        return Today.AddDays(days == 0 ? 7 : days);
    }

    /// <summary>A school with an absent teacher on approved leave for one Monday, whose 09:00 to 10:00 lesson needs cover.</summary>
    private sealed record Lesson(int SchoolId, int CampusId, int OfferingId, int AbsentId, Guid AbsentPublicId, Guid SlotPublicId, DateOnly Monday);

    private static async Task<Lesson> SetUpLessonAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);

        var absent = UserDetails.Create(school.Id, "Asad", null, "Absent", UserType.Teacher, null);
        await TestApp.AddAsync(absent);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var course = Course.Create(school.Id, offering.Id, "Math", absent.Id, campusId);
        await TestApp.AddAsync(course);
        var slot = TimetableSlot.Create(school.Id, course.Id, campusId, Weekday.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), null);
        await TestApp.AddAsync(slot);

        var monday = NextMonday();
        var leave = LeaveApplication.Apply(school.Id, campusId, absent.Id, LeaveType.Sick, monday, monday, 1, "Fever, doctor's note attached.");
        leave.Approve(null, 0, "test-approver", DateTimeOffset.UtcNow);
        await TestApp.AddAsync(leave);

        return new Lesson(school.Id, campusId, offering.Id, absent.Id, absent.PublicId, slot.PublicId, monday);
    }

    /// <summary>A person on the campus, eligible or not, optionally teaching a lesson that overlaps the 09:00 to 10:00 lesson.</summary>
    private static async Task<Guid> AddTeacherAsync(Lesson lesson, string first, bool eligible, bool teachesAtNine = false)
    {
        var person = UserDetails.Create(lesson.SchoolId, first, null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(person);
        await TestApp.AddAsync(StaffProfile.CreateTeaching(
            lesson.SchoolId, person.Id, lesson.CampusId, $"EMP-{first}", StaffContractType.Permanent,
            new DateOnly(1990, 1, 1), new DateOnly(2020, 1, 1), Today, "B.Ed", 30, eligible));
        if (teachesAtNine)
        {
            var course = Course.Create(lesson.SchoolId, lesson.OfferingId, $"{first}'s class", person.Id, lesson.CampusId);
            await TestApp.AddAsync(course);
            await TestApp.AddAsync(TimetableSlot.Create(lesson.SchoolId, course.Id, lesson.CampusId, Weekday.Monday, new TimeOnly(9, 30), new TimeOnly(10, 30), null));
        }

        return person.PublicId;
    }

    private static async Task<IReadOnlyList<SubstitutionPeriodDto>> PeriodsAsync(Lesson lesson, bool uncoveredOnly = false) =>
        await TestApp.SendAsync<IReadOnlyList<SubstitutionPeriodDto>>(new GetSubstitutionPeriodsQuery
        {
            From = lesson.Monday,
            To = lesson.Monday,
            CampusId = await TestApp.MainCampusPublicIdAsync(lesson.SchoolId),
            UncoveredOnly = uncoveredOnly,
        });

    [Test]
    public async Task ShouldRefuseCandidatesForADateThatIsNotOnTheLessonsWeekday()
    {
        var lesson = await SetUpLessonAsync("Sub Weekday", "sub-weekday.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<SubstituteCandidateDto>>(
            new GetSubstituteCandidatesQuery { SlotId = lesson.SlotPublicId, Date = lesson.Monday.AddDays(1) }));
    }

    [Test]
    public async Task ShouldListTheLessonOfAnAbsentTeacherAsUncovered()
    {
        var lesson = await SetUpLessonAsync("Sub Uncovered", "sub-uncovered.localhost");
        TestApp.UseTenant(lesson.SchoolId);

        var row = (await PeriodsAsync(lesson)).ShouldHaveSingleItem();

        row.SlotId.ShouldBe(lesson.SlotPublicId);
        row.Status.ShouldBe(SubstitutionStatus.Uncovered);
        row.AbsentTeacherName.ShouldBe("Asad Absent");
        row.AssignmentId.ShouldBeNull();
    }

    [Test]
    public async Task ShouldCoverTheLessonWithAnEligibleFreeTeacherForThatDateOnly()
    {
        var lesson = await SetUpLessonAsync("Sub Assign", "sub-assign.localhost");
        var substitute = await AddTeacherAsync(lesson, "Hina", eligible: true);
        TestApp.UseTenant(lesson.SchoolId);

        var assignment = await TestApp.SendAsync<Guid>(new AssignSubstituteCommand { SlotId = lesson.SlotPublicId, Date = lesson.Monday, SubstituteId = substitute });

        var row = (await PeriodsAsync(lesson)).ShouldHaveSingleItem();
        row.Status.ShouldBe(SubstitutionStatus.Covered);
        row.AssignmentId.ShouldBe(assignment);
        row.SubstituteName.ShouldBe("Hina Teacher");
        (await PeriodsAsync(lesson, uncoveredOnly: true)).ShouldBeEmpty();
        // The weekly timetable is unchanged: the substitute gets no lesson of their own.
        var candidates = await TestApp.SendAsync<IReadOnlyList<SubstituteCandidateDto>>(new GetSubstituteCandidatesQuery { SlotId = lesson.SlotPublicId, Date = lesson.Monday });
        candidates.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldCountTheLessonsOfALeaveThatHaveNoSubstituteYet()
    {
        var lesson = await SetUpLessonAsync("Sub Uncovered", "sub-uncovered.localhost");
        var substitute = await AddTeacherAsync(lesson, "Hina", eligible: true);
        TestApp.UseTenant(lesson.SchoolId);

        (await CountUncoveredAsync(lesson)).ShouldBe(1);

        await TestApp.SendAsync<Guid>(new AssignSubstituteCommand { SlotId = lesson.SlotPublicId, Date = lesson.Monday, SubstituteId = substitute });

        (await CountUncoveredAsync(lesson)).ShouldBe(0);
    }

    private static async Task<int> CountUncoveredAsync(Lesson lesson)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await SubstituteAlerts.UncoveredLessonCountAsync(context, lesson.SchoolId, lesson.AbsentId, lesson.Monday, lesson.Monday, CancellationToken.None);
    }

    [Test]
    public async Task ShouldRefuseACoverWhenTheTeacherIsNotOnApprovedLeaveThatDay()
    {
        var lesson = await SetUpLessonAsync("Sub No Leave", "sub-no-leave.localhost");
        var substitute = await AddTeacherAsync(lesson, "Hina", eligible: true);
        TestApp.UseTenant(lesson.SchoolId);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new AssignSubstituteCommand
        {
            SlotId = lesson.SlotPublicId,
            Date = lesson.Monday.AddDays(7),
            SubstituteId = substitute,
        }));
    }

    [Test]
    public async Task ShouldRefuseANotEligibleOrBusySubstituteAndALessonCoveredTwice()
    {
        var lesson = await SetUpLessonAsync("Sub Refuse", "sub-refuse.localhost");
        var notEligible = await AddTeacherAsync(lesson, "Omar", eligible: false);
        var busy = await AddTeacherAsync(lesson, "Zara", eligible: true, teachesAtNine: true);
        var free = await AddTeacherAsync(lesson, "Hina", eligible: true);
        TestApp.UseTenant(lesson.SchoolId);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new AssignSubstituteCommand { SlotId = lesson.SlotPublicId, Date = lesson.Monday, SubstituteId = notEligible }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new AssignSubstituteCommand { SlotId = lesson.SlotPublicId, Date = lesson.Monday, SubstituteId = busy }));
        await TestApp.SendAsync<Guid>(new AssignSubstituteCommand { SlotId = lesson.SlotPublicId, Date = lesson.Monday, SubstituteId = free });
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new AssignSubstituteCommand { SlotId = lesson.SlotPublicId, Date = lesson.Monday, SubstituteId = free }));
    }

    [Test]
    public async Task ShouldListOnlyEligibleFreeTeachersAsCandidatesFewestLessonsFirst()
    {
        var lesson = await SetUpLessonAsync("Sub Candidates", "sub-candidates.localhost");
        await AddTeacherAsync(lesson, "Omar", eligible: false);
        await AddTeacherAsync(lesson, "Zara", eligible: true, teachesAtNine: true);
        var hina = await AddTeacherAsync(lesson, "Hina", eligible: true);
        TestApp.UseTenant(lesson.SchoolId);

        var candidates = await TestApp.SendAsync<IReadOnlyList<SubstituteCandidateDto>>(new GetSubstituteCandidatesQuery { SlotId = lesson.SlotPublicId, Date = lesson.Monday });

        candidates.Select(c => c.Id).ShouldBe([hina]);
        candidates.Single().WeeklyPeriods.ShouldBe(0);
    }

    [Test]
    public async Task ShouldCancelWithAReasonAndReopenTheLessonAsUncovered()
    {
        var lesson = await SetUpLessonAsync("Sub Cancel", "sub-cancel.localhost");
        var substitute = await AddTeacherAsync(lesson, "Hina", eligible: true);
        TestApp.UseTenant(lesson.SchoolId);
        var assignment = await TestApp.SendAsync<Guid>(new AssignSubstituteCommand { SlotId = lesson.SlotPublicId, Date = lesson.Monday, SubstituteId = substitute });

        await TestApp.SendAsync(new CancelSubstituteCommand { Id = assignment, Reason = "Substitute fell ill." });

        var rows = await PeriodsAsync(lesson);
        rows.Select(r => r.Status).ShouldBe([SubstitutionStatus.Uncovered, SubstitutionStatus.Cancelled], ignoreOrder: true);
        await Should.ThrowAsync<InvalidOperationException>(() => TestApp.SendAsync(new CancelSubstituteCommand { Id = assignment, Reason = "Again." }));
    }

    [Test]
    public async Task ShouldRefuseCoverFromAnotherSchoolAndHideItsLessons()
    {
        var mine = await SetUpLessonAsync("Sub Mine", "sub-mine.localhost");
        var theirs = await SetUpLessonAsync("Sub Theirs", "sub-theirs.localhost");
        var substitute = await AddTeacherAsync(theirs, "Hina", eligible: true);

        TestApp.UseTenant(mine.SchoolId);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(new AssignSubstituteCommand { SlotId = theirs.SlotPublicId, Date = theirs.Monday, SubstituteId = substitute }));
        await Should.ThrowAsync<NotFoundException>(() => PeriodsAsync(theirs));
        var listed = await TestApp.SendAsync<IReadOnlyList<SubstitutionPeriodDto>>(new GetSubstitutionPeriodsQuery { From = theirs.Monday, To = theirs.Monday });
        listed.Select(r => r.SlotId).ShouldNotContain(theirs.SlotPublicId);
    }

    [Test]
    public async Task ShouldRefuseAUserWithNoCampusAssignment()
    {
        var lesson = await SetUpLessonAsync("Sub Campus", "sub-campus.localhost");
        await TestApp.RunAsUserAsync(lesson.SchoolId, "clerk@sub-campus.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(lesson.SchoolId);

        await Should.ThrowAsync<ForbiddenAccessException>(() => PeriodsAsync(lesson));
    }

    [Test]
    public async Task ShouldRefuseTheTimetableModuleWhenItIsNotEnabled()
    {
        var school = await TestApp.AddSchoolAsync("Sub Module", "sub-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@sub-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<SubstitutionPeriodDto>>(new GetSubstitutionPeriodsQuery
        {
            From = NextMonday(),
            To = NextMonday(),
        }));
    }

    [Test]
    public async Task ShouldRefuseARangeOfMoreThan62Days()
    {
        var lesson = await SetUpLessonAsync("Sub Range", "sub-range.localhost");
        TestApp.UseTenant(lesson.SchoolId);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<SubstitutionPeriodDto>>(new GetSubstitutionPeriodsQuery
        {
            From = lesson.Monday,
            To = lesson.Monday.AddDays(63),
        }));
    }
}
