using EducationPortal.Application.Academics.Queries.GetSections;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.SetEnrolmentRollNumber;
using EducationPortal.Application.Academics.Commands.SetSectionRoster;
using EducationPortal.Application.Attendance.Commands.SaveDailyRegister;
using EducationPortal.Application.Attendance.Commands.SetRegisterLock;
using EducationPortal.Application.Attendance.Queries.GetAttendanceCorrections;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Attendance.Queries.GetAttendanceLockHistory;
using EducationPortal.Application.Attendance.Queries.GetAttendanceRegisters;
using EducationPortal.Application.Attendance.Queries.GetDailyRegister;
using EducationPortal.Application.Attendance.Queries.GetUnmarkedSections;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Attendance;

/// <summary>
/// The daily attendance register (EDP-33). A register is saved for the whole roll of a course, opens with every student Present,
/// queues one absence alert per absent student and academic-notice guardian, and is refused for a future date, an incomplete or
/// foreign roll, a closed period, a course of another school, a teacher who does not teach the course, a campus the user is not
/// assigned to, and a school without the Attendance module.
/// </summary>
public class AttendanceRegisterTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    /// <summary>A class set up for a test: the school, its course and roll, the course's teacher and the main campus.</summary>
    internal sealed record Class(EntityIds School, Guid SectionId, Guid ClassOfferingId, Guid Ali, Guid Sara, Guid Zain, int CampusId, TeacherRef Teacher);

    /// <summary>A teacher of the school: the person's key and public id.</summary>
    internal sealed record TeacherRef(int PersonId, Guid PublicId);

    [Test]
    public async Task ShouldSaveTheRegisterAndReadItBackWithItsCountsAndPercentage()
    {
        var setUp = await SetUpClassAsync("Register One", "register-one.localhost");

        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, "Unwell"),
                new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Late, null),
            ],
        });

        var register = await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today });
        register.Saved.ShouldBeTrue();
        register.Students.Select(s => (s.Name, s.Status, s.Remarks)).ShouldBe([
            ("Ali Khan", AttendanceStatus.Present, null),
            ("Sara Khan", AttendanceStatus.Absent, "Unwell"),
            ("Zain Khan", AttendanceStatus.Late, null),
        ]);
        register.Counts.Present.ShouldBe(1);
        register.Counts.Absent.ShouldBe(1);
        register.Counts.Late.ShouldBe(1);
        register.Counts.Percentage.ShouldBe(66.7m);

        var list = await TestApp.SendAsync<IReadOnlyList<AttendanceRegisterSummaryDto>>(new GetAttendanceRegistersQuery { SectionId = setUp.SectionId });
        var saved = list.ShouldHaveSingleItem();
        saved.Counts.Percentage.ShouldBe(66.7m);
        saved.CampusName.ShouldNotBeEmpty();
    }

    [Test]
    public async Task ShouldShowEveryStudentPresentForAnUnsavedDayAndKeepTheUpdatedSaveAsOneRegister()
    {
        var setUp = await SetUpClassAsync("Register Default", "register-default.localhost");

        var unsaved = await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today });
        unsaved.Saved.ShouldBeFalse();
        unsaved.Students.All(s => s.Status == AttendanceStatus.Present).ShouldBeTrue();
        unsaved.Counts.Percentage.ShouldBe(100m);

        await SaveAllPresentAsync(setUp, Today);
        await SaveAllPresentAsync(setUp, Today);

        (await TestApp.CountAsync<AttendanceRegister>()).ShouldBe(1);
        (await TestApp.CountAsync<AttendanceMark>()).ShouldBe(3);
    }

    [Test]
    public async Task ShouldQueueOneAbsenceAlertPerAcademicNoticeGuardianAndNotDuplicateItOnResave()
    {
        var setUp = await SetUpClassAsync("Register Alerts", "register-alerts.localhost");
        var notified = await AddGuardianAsync(setUp, setUp.Sara, receivesAcademicNotices: true, "+15555550121");
        await AddGuardianAsync(setUp, setUp.Sara, receivesAcademicNotices: false, "+15555550122");
        var absent = new[]
        {
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, null),
            new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
        };

        await SaveMarksAsync(setUp, Today, absent);
        await SaveMarksAsync(setUp, Today, absent);

        (await TestApp.CountAsync<AttendanceAbsenceAlert>()).ShouldBe(1);
        (await GuardianOfAlertAsync()).ShouldBe(notified);
    }

    [Test]
    public async Task ShouldQueueOneAbsenceNoticeToTheGuardianAccountAndNotOnResave()
    {
        var setUp = await SetUpClassAsync("Register Notices", "register-notices.localhost");
        var guardian = await AddGuardianAsync(setUp, setUp.Sara, receivesAcademicNotices: true, "+15555550131");
        var account = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "register-notices.localhost", "hina", guardian);
        await RunAsAdministratorAgainAsync(setUp.School.Id, "register-notices.localhost");
        var absent = new[]
        {
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, null),
            new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
        };

        await SaveMarksAsync(setUp, Today, absent);
        await SaveMarksAsync(setUp, Today, absent);

        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(setUp.School.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notices = await context.OutboxMessages
            .Where(m => m.RecipientAccountId == account && m.Channel == OutboxChannel.InApp && m.SourceKey.StartsWith("absence:"))
            .ToListAsync();
        notices.Count.ShouldBe(1);
    }

    [Test]
    public async Task ShouldShowTheHolidayAndMarkTheStudentWithApprovedLeaveOnTheRoll()
    {
        var setUp = await SetUpClassAsync("Register Holiday Leave", "register-holiday-leave.localhost");
        await AddHolidayAndApprovedLeaveAsync(setUp, Today, setUp.Sara);

        var register = await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today });

        register.HolidayTitle.ShouldBe("Founders Day");
        register.Students.Single(s => s.Name == "Sara Khan").OnApprovedLeave.ShouldBeTrue();
        register.Students.Single(s => s.Name == "Ali Khan").OnApprovedLeave.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldPreMarkAStudentOnApprovedLeaveAsExcusedUntilTheTeacherMarksThem()
    {
        var setUp = await SetUpClassAsync("Register Leave Excused", "register-leave-excused.localhost");
        await AddHolidayAndApprovedLeaveAsync(setUp, Today, setUp.Sara);

        var register = await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today });
        register.Students.Single(s => s.Name == "Sara Khan").Status.ShouldBe(AttendanceStatus.Excused);
        register.Students.Single(s => s.Name == "Ali Khan").Status.ShouldBe(AttendanceStatus.Present);

        await SaveMarksAsync(setUp, Today,
        [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
        ]);
        register = await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today });
        register.Students.Single(s => s.Name == "Sara Khan").Status.ShouldBe(AttendanceStatus.Present);
    }

    [Test]
    public async Task ShouldNotShowAHolidayOrLeaveOutsideTheirDates()
    {
        var setUp = await SetUpClassAsync("Register Holiday Dates", "register-holiday-dates.localhost");
        await AddHolidayAndApprovedLeaveAsync(setUp, Today.AddDays(1), setUp.Sara);

        var register = await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today });

        register.HolidayTitle.ShouldBeNull();
        register.Students.ShouldAllBe(s => !s.OnApprovedLeave);
    }

    [Test]
    public async Task ShouldShowEachStudentsRollNumberOnTheRoll()
    {
        var setUp = await SetUpClassAsync("Register Roll Numbers", "register-roll-numbers.localhost");
        var saraEnrolment = await EnrolmentIdOfAsync(setUp.Sara);
        await TestApp.SendAsync(new SetEnrolmentRollNumberCommand { EnrolmentId = saraEnrolment, RollNumber = "12" });

        var register = await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today });

        register.Students.Single(s => s.Name == "Sara Khan").RollNumber.ShouldBe("12");
        register.Students.Single(s => s.Name == "Ali Khan").RollNumber.ShouldBeNull();
    }

    /// <summary>The enrolment of a student in the class the test set up.</summary>
    private static async Task<Guid> EnrolmentIdOfAsync(Guid student)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var studentId = await context.UserDetails.AsNoTracking().Where(u => u.PublicId == student).Select(u => u.Id).SingleAsync();
        return await context.Enrolments.AsNoTracking()
            .Where(e => e.StudentUserDetailsId == studentId)
            .Select(e => e.PublicId)
            .SingleAsync();
    }

    [Test]
    public async Task ShouldListOnlyTheSectionsWithNoRegisterOnTheDay()
    {
        var setUp = await SetUpClassAsync("Register Not Yet Marked", "register-not-yet-marked.localhost");
        var second = await CreateSecondSectionAsync(setUp, "B");
        await SaveMarksAsync(setUp, Today, [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
        ]);

        var unmarked = await TestApp.SendAsync<IReadOnlyList<UnmarkedSectionDto>>(new GetUnmarkedSectionsQuery { Date = Today });

        unmarked.Select(s => s.SectionId).ShouldBe([second]);
    }

    [Test]
    public async Task ShouldRefuseTheNotYetMarkedListForAFutureDay()
    {
        await SetUpClassAsync("Register Not Yet Marked Future", "register-not-yet-marked-future.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<UnmarkedSectionDto>>(
            new GetUnmarkedSectionsQuery { Date = Today.AddDays(1) }));
    }

    /// <summary>Adds a one-day holiday for the class's campus on a day, and an approved leave of one student on the same day.</summary>
    private static async Task AddHolidayAndApprovedLeaveAsync(Class setUp, DateOnly day, Guid student)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.Holidays.Add(Holiday.Create(setUp.School.Id, setUp.CampusId, "Founders Day", day, day, HolidayType.School, HolidayAudience.Students, isTentative: false));
        var studentId = await context.UserDetails.Where(u => u.PublicId == student).Select(u => u.Id).SingleAsync();
        var leave = StudentLeaveRequest.Create(setUp.School.Id, setUp.CampusId, studentId, setUp.Teacher.PersonId, day, day, "Family visit");
        leave.Approve(setUp.Teacher.PersonId, DateTimeOffset.UtcNow, null);
        context.StudentLeaveRequests.Add(leave);
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldFilterTheSavedRegistersByLockAndNameWhoMarkedThem()
    {
        var setUp = await SetUpClassAsync("Register Lock Filter", "register-lock-filter.localhost");
        await SaveMarksAsync(setUp, Today, [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
        ]);
        var register = await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today });
        await TestApp.SendAsync(new SetAttendanceRegisterLockCommand { RegisterId = register.RegisterId!.Value, Locked = true });

        var locked = await TestApp.SendAsync<IReadOnlyList<AttendanceRegisterSummaryDto>>(new GetAttendanceRegistersQuery { SectionId = setUp.SectionId, Locked = true });
        var open = await TestApp.SendAsync<IReadOnlyList<AttendanceRegisterSummaryDto>>(new GetAttendanceRegistersQuery { SectionId = setUp.SectionId, Locked = false });

        locked.ShouldHaveSingleItem().Locked.ShouldBeTrue();
        open.ShouldBeEmpty();
    }

    /// <summary>Runs again as the school's administrator, after a guardian account was created in the test.</summary>
    private static async Task RunAsAdministratorAgainAsync(int schoolId, string domain)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var administrator = await userManager.FindByNameAsync($"admin@{domain}");
        TestApp.RunAsExistingUser(schoolId, administrator!.Id, [Roles.Administrator]);
    }

    [Test]
    public async Task ShouldRefuseAFutureDate()
    {
        var setUp = await SetUpClassAsync("Register Future", "register-future.localhost");

        await Should.ThrowAsync<ValidationException>(() => SaveAllPresentAsync(setUp, Today.AddDays(1)));
    }

    [Test]
    public async Task ShouldTakeTheSchoolsOwnDayAsTodayNotTheUtcDay()
    {
        // UTC+14: for most of the day this school is already on tomorrow's UTC date.
        var country = await TestApp.AddCountryAsync("ZY", "Far East Register", ["en"], "en", "Pacific/Kiritimati", "USD");
        var setUp = await SetUpClassAsync("Register Zone", "register-zone.localhost", countryId: country.Id);
        var schoolToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Pacific/Kiritimati"));

        await SaveAllPresentAsync(setUp, schoolToday);

        await Should.ThrowAsync<ValidationException>(() => SaveAllPresentAsync(setUp, schoolToday.AddDays(1)));
    }

    [Test]
    public async Task ShouldRefuseAnIncompleteRoll()
    {
        var setUp = await SetUpClassAsync("Register Incomplete", "register-incomplete.localhost");

        await Should.ThrowAsync<ValidationException>(() => SaveMarksAsync(setUp, Today, [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
        ]));
    }

    [Test]
    public async Task ShouldRefuseAStudentWhoIsNotInTheClassAndAStudentMarkedTwice()
    {
        var setUp = await SetUpClassAsync("Register Roll", "register-roll.localhost");
        var stranger = await TestApp.SendAsync<Guid>(AdmissionFor("Outside", "Pupil"));

        await Should.ThrowAsync<ValidationException>(() => SaveMarksAsync(setUp, Today, [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
            new AttendanceMarkInput(stranger, AttendanceStatus.Present, null),
        ]));
        await Should.ThrowAsync<ValidationException>(() => SaveMarksAsync(setUp, Today, [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Absent, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
        ]));
    }

    [Test]
    public async Task ShouldAnswer422WithTheLockCodeOverHttpForAClosedDay()
    {
        const string domain = "register-lock-http.localhost";
        var setUp = await SetUpClassAsync("Register Lock Http", domain, withDataLocks: true);
        TestApp.UseTenant(setUp.School.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = await CampusPublicIdAsync(setUp.School.Id),
            Section = DataLockSection.AttendanceStudentDaily,
            CutoffDate = Today.AddDays(-3),
        });

        using var session = TestHttp.CreateDevelopmentSession(domain);
        (await session.SignInAsync($"admin@{domain}", TestApp.AdministratorPassword)).Dispose();
        using var response = await session.PutAsync("/api/AttendanceRegisters/daily", new
        {
            sectionId = setUp.SectionId,
            date = Today.AddDays(-3),
            marks = new[]
            {
                new { studentId = setUp.Ali, status = "Present", remarks = (string?)null },
                new { studentId = setUp.Sara, status = "Present", remarks = (string?)null },
                new { studentId = setUp.Zain, status = "Present", remarks = (string?)null },
            },
        });

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.UnprocessableEntity);
        var problem = await System.Net.Http.Json.HttpContentJsonExtensions.ReadFromJsonAsync<System.Text.Json.JsonElement>(response.Content);
        problem.GetProperty("code").GetString().ShouldBe("DATA_LOCK_VIOLATION");
    }

    [Test]
    public async Task ShouldRefuseAClosedDayOfTheCampusPeriodLock()
    {
        var setUp = await SetUpClassAsync("Register Locked", "register-locked.localhost", withDataLocks: true);
        TestApp.UseTenant(setUp.School.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = await CampusPublicIdAsync(setUp.School.Id),
            Section = DataLockSection.AttendanceStudentDaily,
            CutoffDate = Today.AddDays(-3),
        });

        await Should.ThrowAsync<DataLockViolationException>(() => SaveAllPresentAsync(setUp, Today.AddDays(-3)));
        await SaveAllPresentAsync(setUp, Today.AddDays(-2));
    }

    [Test]
    public async Task ShouldNotFindTheCourseOfAnotherSchool()
    {
        var mine = await SetUpClassAsync("Register Mine", "register-mine.localhost");
        var theirs = await SetUpClassAsync("Register Theirs", "register-theirs.localhost");
        TestApp.UseTenant(mine.School.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = theirs.SectionId, Date = Today }));
        await Should.ThrowAsync<NotFoundException>(() => SaveAllPresentAsync(theirs, Today));
    }

    [Test]
    public async Task ShouldRefuseTheRegisterWhenTheAttendanceModuleIsOff()
    {
        var setUp = await SetUpClassAsync("Register No Module", "register-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today }));
        refused.ModuleCode.ShouldBe(ModuleCode.Attendance);
    }

    [Test]
    public async Task ShouldLetTheCourseTeacherMarkTheirOwnCourseButNotAnotherTeachersOne()
    {
        var setUp = await SetUpClassAsync("Register Teacher", "register-teacher.localhost");
        await MakeTeacherAccountAsync(setUp, "own.teacher@register-teacher.localhost", campusAssigned: true);

        await SaveAllPresentAsync(setUp, Today);
        (await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today })).Saved.ShouldBeTrue();

        var otherSection = await CreateOtherTeachersSectionAsync(setUp);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = otherSection, Date = Today }));
        // The signed-in teacher is not assigned to the other section of the same class, so saving it is refused too.
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = otherSection,
            Date = Today,
            Marks = [new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null)],
        }));
    }

    [Test]
    public async Task ShouldLetASubstituteCoveringTheClassTakeTheRegisterOnTheCoveredDay()
    {
        var setUp = await SetUpClassAsync("Register Substitute", "register-substitute.localhost");
        TestApp.UseTenant(setUp.School.Id);
        var nadia = UserDetails.Create(setUp.School.Id, "Nadia", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(nadia);
        await MakeTeacherAccountAsync(setUp, "nadia@register-substitute.localhost", campusAssigned: true, personId: nadia.Id);

        var covered = await SubstitutionDateAsync(setUp.School.Id);
        await CoverFirstLessonAsync(setUp, nadia.Id, covered);

        (await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = covered })).ShouldNotBeNull();
    }

    /// <summary>Today in the school's country time zone (UTC when it has none), the day a substitution is checked against.</summary>
    private static async Task<DateOnly> SubstitutionDateAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var timeZoneId = await context.Schools.Where(s => s.Id == schoolId)
            .Join(context.Countries, s => s.CountryId, c => c.Id, (s, c) => c.TimeZoneId)
            .SingleOrDefaultAsync();
        return EducationPortal.Application.DataLocks.Common.DataLockRules.TodayIn(TimeProvider.System, timeZoneId);
    }

    /// <summary>Makes the substitute cover the class's first lesson on the date.</summary>
    private static async Task CoverFirstLessonAsync(Class setUp, int substituteId, DateOnly date)
    {
        TestApp.UseTenant(setUp.School.Id);
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(setUp.School.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var courseId = await context.Courses.Where(c => c.SchoolId == setUp.School.Id).Select(c => c.Id).SingleAsync();
        var slot = TimetableSlot.Create(setUp.School.Id, courseId, setUp.CampusId, Weekday.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), null);
        await TestApp.AddAsync(slot);
        await TestApp.AddAsync(SubstituteAssignment.Assign(setUp.School.Id, setUp.CampusId, slot.Id, date, setUp.Teacher.PersonId, substituteId));
    }

    [Test]
    public async Task ShouldRefuseATeacherWhoIsNotAssignedToTheCampus()
    {
        var setUp = await SetUpClassAsync("Register Campus", "register-campus.localhost");
        await MakeTeacherAccountAsync(setUp, "unassigned.teacher@register-campus.localhost", campusAssigned: false);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today }));
    }

    [Test]
    public async Task ShouldFilterTheCorrectionLogByCampusAndByThePersonWhoChangedTheMark()
    {
        var setUp = await SetUpClassAsync("Register Filter", "register-filter.localhost");
        await SaveAllPresentAsync(setUp, Today);
        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            CorrectionReason = "Confirmed by the parent",
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, null),
                new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
            ],
        });

        var byCampus = await TestApp.SendAsync<IReadOnlyList<AttendanceCorrectionDto>>(new GetAttendanceCorrectionsQuery { CampusId = await CampusPublicIdAsync(setUp.School.Id) });
        byCampus.ShouldHaveSingleItem();

        // An unknown person is a 404, the same as every other filter on a public id.
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<AttendanceCorrectionDto>>(new GetAttendanceCorrectionsQuery { ChangedById = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldRefuseAChangedMarkWithoutAReasonAndKeepTheReasonedCorrection()
    {
        var setUp = await SetUpClassAsync("Register Correction", "register-correction.localhost");
        await SaveAllPresentAsync(setUp, Today);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, null),
                new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
            ],
        }));

        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            CorrectionReason = "Confirmed by the parent",
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, null),
                new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
            ],
        });

        var corrections = await TestApp.SendAsync<IReadOnlyList<AttendanceCorrectionDto>>(new GetAttendanceCorrectionsQuery { SectionId = setUp.SectionId });
        corrections.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            c => c.StudentName.ShouldBe("Sara Khan"),
            c => c.OldStatus.ShouldBe(AttendanceStatus.Present),
            c => c.NewStatus.ShouldBe(AttendanceStatus.Absent),
            c => c.Reason.ShouldBe("Confirmed by the parent"));
    }

    [Test]
    public async Task ShouldFilterTheCorrectionLogBySection()
    {
        var setUp = await SetUpClassAsync("Register Section Filter", "register-section-filter.localhost");
        var second = await CreateSecondSectionAsync(setUp, "B");
        await TestApp.SendAsync(new SetSectionRosterCommand { SectionId = second, StudentIds = [setUp.Ali, setUp.Sara, setUp.Zain] });

        await SaveAllPresentAsync(setUp, Today);
        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            CorrectionReason = "Section A correction",
            Marks = [new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null), new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, null), new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null)],
        });
        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = second,
            Date = Today,
            Marks = [new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null), new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null), new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null)],
        });
        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = second,
            Date = Today,
            CorrectionReason = "Section B correction",
            Marks = [new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null), new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Late, null), new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null)],
        });

        var onlyA = await TestApp.SendAsync<IReadOnlyList<AttendanceCorrectionDto>>(new GetAttendanceCorrectionsQuery { SectionId = setUp.SectionId });
        onlyA.ShouldHaveSingleItem().Reason.ShouldBe("Section A correction");

        var onlyB = await TestApp.SendAsync<IReadOnlyList<AttendanceCorrectionDto>>(new GetAttendanceCorrectionsQuery { SectionId = second });
        onlyB.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            c => c.SectionId.ShouldBe(second),
            c => c.SectionName.ShouldBe("B"),
            c => c.Reason.ShouldBe("Section B correction"));
    }

    [Test]
    public async Task ShouldLockTheRegisterAgainstTeachersUntilItIsUnlocked()
    {
        var setUp = await SetUpClassAsync("Register Lock", "register-lock.localhost");
        var registerId = await TestApp.SendAsync<Guid>(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
            ],
        });

        await TestApp.SendAsync(new SetAttendanceRegisterLockCommand { RegisterId = registerId, Locked = true });
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            CorrectionReason = "Late correction",
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Late, null),
                new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
            ],
        }));

        await TestApp.SendAsync(new SetAttendanceRegisterLockCommand { RegisterId = registerId, Locked = false, Reason = "Biometric punch arrived late" });
        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            CorrectionReason = "Late correction",
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Late, null),
                new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
            ],
        });
    }

    [Test]
    public async Task ShouldRefuseALockFromATeacherWithoutTheApproveRight()
    {
        var setUp = await SetUpClassAsync("Register Lock Denied", "register-lock-denied.localhost");
        var registerId = await TestApp.SendAsync<Guid>(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
            ],
        });
        await MakeTeacherAccountAsync(setUp, "lock.teacher@register-lock-denied.localhost", campusAssigned: true);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SetAttendanceRegisterLockCommand { RegisterId = registerId, Locked = true }));
    }

    /// <summary>A school with the Attendance module, a class of three active students enrolled, a teacher's course and an administrator.</summary>
    [Test]
    public async Task ShouldRefuseAnUnlockWithoutAReason()
    {
        var setUp = await SetUpClassAsync("Register Unlock Reason", "register-unlock-reason.localhost");
        var registerId = await SaveRegisterAsync(setUp, Today);
        await TestApp.SendAsync(new SetAttendanceRegisterLockCommand { RegisterId = registerId, Locked = true });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new SetAttendanceRegisterLockCommand { RegisterId = registerId, Locked = false, Reason = "   " }));
    }

    [Test]
    public async Task ShouldListTheLockHistoryWithTheUnlockReasonNewestFirst()
    {
        var setUp = await SetUpClassAsync("Register Lock List", "register-lock-list.localhost");
        var registerId = await SaveRegisterAsync(setUp, Today);
        await TestApp.SendAsync(new SetAttendanceRegisterLockCommand { RegisterId = registerId, Locked = true });
        await TestApp.SendAsync(new SetAttendanceRegisterLockCommand { RegisterId = registerId, Locked = false, Reason = "Biometric punch arrived late" });

        var history = await TestApp.SendAsync<IReadOnlyList<AttendanceLockChangeDto>>(new GetAttendanceLockHistoryQuery { SectionId = setUp.SectionId });

        history.Select(h => h.Locked).ShouldBe([false, true]);
        history[0].Reason.ShouldBe("Biometric punch arrived late");
        history[1].Reason.ShouldBeNull();
    }

    [Test]
    public async Task ShouldKeepTheLockHistoryWithTheUnlockReasonAndNoReasonOnALock()
    {
        var setUp = await SetUpClassAsync("Register Lock History", "register-lock-history.localhost");
        var registerId = await SaveRegisterAsync(setUp, Today);

        await TestApp.SendAsync(new SetAttendanceRegisterLockCommand { RegisterId = registerId, Locked = true });
        await TestApp.SendAsync(new SetAttendanceRegisterLockCommand { RegisterId = registerId, Locked = false, Reason = "  Biometric punch arrived late  " });

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var internalId = await context.AttendanceRegisters.Where(r => r.PublicId == registerId).Select(r => r.Id).SingleAsync();
        var history = await context.AttendanceRegisterLockChanges
            .Where(c => c.RegisterId == internalId)
            .OrderBy(c => c.ChangedAt)
            .ToListAsync();

        history.Select(c => c.Locked).ShouldBe([true, false]);
        history[0].Reason.ShouldBeNull();
        history[1].Reason.ShouldBe("Biometric punch arrived late");
    }

    private static Task<Guid> SaveRegisterAsync(Class setUp, DateOnly date) => TestApp.SendAsync<Guid>(new SaveDailyRegisterCommand
    {
        SectionId = setUp.SectionId,
        Date = date,
        Marks =
        [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
        ],
    });

    internal static async Task<Class> SetUpClassAsync(string name, string domain, ModuleCode[]? modules = null, bool withDataLocks = false, int? countryId = null)
    {
        var school = countryId is { } country
            ? await TestApp.AddSchoolAsync(name, domain, country)
            : await TestApp.AddSchoolAsync(name, domain);
        var granted = modules ?? [ModuleCode.Attendance, ModuleCode.Students, ModuleCode.AcademicSetup];
        if (withDataLocks)
        {
            granted = [.. granted, ModuleCode.DataLocks];
        }

        await TestApp.SubscribeAsync(school.Id, granted);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);

        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var course = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(course);
        var section = Section.Create(school.Id, campusId, offering.Id, "A");
        await TestApp.AddAsync(section);
        await TestApp.AddAsync(TeacherSectionAssignment.Create(school.Id, section.Id, teacher.Id));

        var ali = await AdmitAndEnrolAsync("Ali", offering.PublicId);
        var sara = await AdmitAndEnrolAsync("Sara", offering.PublicId);
        var zain = await AdmitAndEnrolAsync("Zain", offering.PublicId);
        await TestApp.SendAsync(new SetSectionRosterCommand { SectionId = section.PublicId, StudentIds = [ali, sara, zain] });

        return new Class(school, section.PublicId, offering.PublicId, ali, sara, zain, campusId, new TeacherRef(teacher.Id, teacher.PublicId));
    }

    private static async Task SaveAllPresentAsync(Class setUp, DateOnly date) =>
        await SaveMarksAsync(setUp, date, [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
        ]);

    internal static async Task SaveMarksAsync(Class setUp, DateOnly date, IReadOnlyList<AttendanceMarkInput> marks) =>
        await TestApp.SendAsync(new SaveDailyRegisterCommand { SectionId = setUp.SectionId, Date = date, Marks = marks });

    private static async Task<Guid> AdmitAndEnrolAsync(string firstName, Guid classOfferingId)
    {
        var student = await TestApp.SendAsync<Guid>(AdmissionFor(firstName, "Khan"));
        await TestApp.SendAsync(new EnrolStudentCommand { StudentId = student, ClassOfferingId = classOfferingId });
        return student;
    }

    private static CreateStudentAdmissionCommand AdmissionFor(string firstName, string lastName) => new()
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
        AdmissionDate = Today,
    };

    private static async Task<Guid> AddGuardianAsync(Class setUp, Guid student, bool receivesAcademicNotices, string phone)
    {
        var parent = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Hina", LastName = "Khan", UserType = UserType.Parent, Phone = phone });
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = parent, StudentId = student });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = parent,
            StudentId = student,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = receivesAcademicNotices,
            ReceivesFinancialNotices = false,
        });
        return parent;
    }

    private static async Task<Guid> GuardianOfAlertAsync()
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var guardianId = await context.AttendanceAbsenceAlerts.Select(a => a.GuardianUserDetailsId).SingleAsync();
        return await context.UserDetails.Where(u => u.Id == guardianId).Select(u => u.PublicId).SingleAsync();
    }

    private static async Task<Guid> CampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId).Select(c => c.PublicId).FirstAsync();
    }

    /// <summary>Signs in as the class's teacher, with a role that gives the Attendance View, Create and Edit rights on all campuses.</summary>
    private static async Task MakeTeacherAccountAsync(Class setUp, string email, bool campusAssigned, int? personId = null)
    {
        var person = personId ?? setUp.Teacher.PersonId;
        var schoolId = setUp.School.Id;
        var userId = await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, []);
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Attendance teacher");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Attendance);
        var campus = await context.Campuses.SingleAsync(c => c.Id == setUp.CampusId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, true, true, true, true, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        if (campusAssigned)
        {
            context.UserCampuses.Add(UserCampus.Create(schoolId, person, setUp.CampusId));
        }

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldShowEverySectionAndRegisterOfTheCampusToAPrincipalWithTheApproveRight()
    {
        var setUp = await SetUpClassAsync("Register Principal", "register-principal.localhost");
        await SaveAllPresentAsync(setUp, Today);
        var other = await CreateOtherTeachersSectionAsync(setUp);
        await MakePrincipalAccountAsync(setUp, "principal@register-principal.localhost");

        var sections = await TestApp.SendAsync<IReadOnlyList<SectionListItemDto>>(new GetSectionsQuery());
        sections.Select(s => s.SectionId).ShouldBe([setUp.SectionId, other], ignoreOrder: true);
        sections.ShouldAllBe(s => s.AcademicYear.Length > 0 && Enum.IsDefined(s.Level));
        (await TestApp.SendAsync<IReadOnlyList<AttendanceRegisterSummaryDto>>(new GetAttendanceRegistersQuery())).ShouldHaveSingleItem();
        (await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { SectionId = setUp.SectionId, Date = Today })).Saved.ShouldBeTrue();
    }

    /// <summary>Signs in as a principal: not assigned to teach any section, with the Attendance View and Approve rights.</summary>
    private static async Task MakePrincipalAccountAsync(Class setUp, string email)
    {
        var schoolId = setUp.School.Id;
        var userId = await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, []);
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var person = UserDetails.Create(schoolId, "Head", null, "Principal", UserType.Principal, null);
        context.UserDetails.Add(person);
        var role = SchoolRole.Create(schoolId, "Attendance principal");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Attendance);
        var campus = await context.Campuses.SingleAsync(c => c.Id == setUp.CampusId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, true, true, false, false, false, true, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, setUp.CampusId));
        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    /// <summary>A second section of the test class, with no teacher assigned. The roster is set by the test.</summary>
    private static async Task<Guid> CreateSecondSectionAsync(Class setUp, string name)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var classOfferingId = await context.ClassOfferings.Where(o => o.PublicId == setUp.ClassOfferingId).Select(o => o.Id).SingleAsync();
        var section = Section.Create(setUp.School.Id, setUp.CampusId, classOfferingId, name);
        context.Sections.Add(section);
        await context.SaveChangesAsync();
        return section.PublicId;
    }

    /// <summary>Another teacher's section of the same class: the signed-in teacher is not assigned to it.</summary>
    private static async Task<Guid> CreateOtherTeachersSectionAsync(Class setUp)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var other = UserDetails.Create(setUp.School.Id, "Other", null, "Teacher", UserType.Teacher, null);
        context.UserDetails.Add(other);
        var classOfferingId = await context.ClassOfferings.Where(o => o.PublicId == setUp.ClassOfferingId).Select(o => o.Id).SingleAsync();
        var section = Section.Create(setUp.School.Id, setUp.CampusId, classOfferingId, "B");
        context.Sections.Add(section);
        await context.SaveChangesAsync();
        context.TeacherSectionAssignments.Add(TeacherSectionAssignment.Create(setUp.School.Id, section.Id, other.Id));
        await context.SaveChangesAsync();
        return section.PublicId;
    }
}
