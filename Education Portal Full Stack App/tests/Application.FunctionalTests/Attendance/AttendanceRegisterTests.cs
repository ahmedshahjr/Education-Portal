using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Attendance.Commands.SaveDailyRegister;
using EducationPortal.Application.Attendance.Commands.SetRegisterLock;
using EducationPortal.Application.Attendance.Queries.GetAttendanceCorrections;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Attendance.Queries.GetAttendanceLockHistory;
using EducationPortal.Application.Attendance.Queries.GetAttendanceRegisters;
using EducationPortal.Application.Attendance.Queries.GetDailyRegister;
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
    private sealed record Class(EntityIds School, Guid CourseId, Guid ClassOfferingId, Guid Ali, Guid Sara, Guid Zain, int CampusId, TeacherRef Teacher);

    /// <summary>A teacher of the school: the person's key and public id.</summary>
    private sealed record TeacherRef(int PersonId, Guid PublicId);

    [Test]
    public async Task ShouldSaveTheRegisterAndReadItBackWithItsCountsAndPercentage()
    {
        var setUp = await SetUpClassAsync("Register One", "register-one.localhost");

        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            CourseId = setUp.CourseId,
            Date = Today,
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, "Unwell"),
                new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Late, null),
            ],
        });

        var register = await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { CourseId = setUp.CourseId, Date = Today });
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

        var list = await TestApp.SendAsync<IReadOnlyList<AttendanceRegisterSummaryDto>>(new GetAttendanceRegistersQuery { CourseId = setUp.CourseId });
        list.ShouldHaveSingleItem().Counts.Percentage.ShouldBe(66.7m);
    }

    [Test]
    public async Task ShouldShowEveryStudentPresentForAnUnsavedDayAndKeepTheUpdatedSaveAsOneRegister()
    {
        var setUp = await SetUpClassAsync("Register Default", "register-default.localhost");

        var unsaved = await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { CourseId = setUp.CourseId, Date = Today });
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

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { CourseId = theirs.CourseId, Date = Today }));
        await Should.ThrowAsync<NotFoundException>(() => SaveAllPresentAsync(theirs, Today));
    }

    [Test]
    public async Task ShouldRefuseTheRegisterWhenTheAttendanceModuleIsOff()
    {
        var setUp = await SetUpClassAsync("Register No Module", "register-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { CourseId = setUp.CourseId, Date = Today }));
        refused.ModuleCode.ShouldBe(ModuleCode.Attendance);
    }

    [Test]
    public async Task ShouldLetTheCourseTeacherMarkTheirOwnCourseButNotAnotherTeachersOne()
    {
        var setUp = await SetUpClassAsync("Register Teacher", "register-teacher.localhost");
        await MakeTeacherAccountAsync(setUp, "own.teacher@register-teacher.localhost", campusAssigned: true);

        await SaveAllPresentAsync(setUp, Today);
        (await TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { CourseId = setUp.CourseId, Date = Today })).Saved.ShouldBeTrue();

        var otherCourse = await CreateOtherTeachersCourseAsync(setUp);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { CourseId = otherCourse, Date = Today }));
        // The other teacher has no section in this class, so the register is refused even though the course is in the same class.
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            CourseId = otherCourse,
            Date = Today,
            Marks = [new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null)],
        }));
    }

    [Test]
    public async Task ShouldRefuseATeacherWhoIsNotAssignedToTheCampus()
    {
        var setUp = await SetUpClassAsync("Register Campus", "register-campus.localhost");
        await MakeTeacherAccountAsync(setUp, "unassigned.teacher@register-campus.localhost", campusAssigned: false);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<DailyRegisterDto>(new GetDailyRegisterQuery { CourseId = setUp.CourseId, Date = Today }));
    }

    [Test]
    public async Task ShouldFilterTheCorrectionLogByCampusAndByThePersonWhoChangedTheMark()
    {
        var setUp = await SetUpClassAsync("Register Filter", "register-filter.localhost");
        await SaveAllPresentAsync(setUp, Today);
        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            CourseId = setUp.CourseId,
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
            CourseId = setUp.CourseId,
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
            CourseId = setUp.CourseId,
            Date = Today,
            CorrectionReason = "Confirmed by the parent",
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, null),
                new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
            ],
        });

        var corrections = await TestApp.SendAsync<IReadOnlyList<AttendanceCorrectionDto>>(new GetAttendanceCorrectionsQuery { CourseId = setUp.CourseId });
        corrections.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            c => c.StudentName.ShouldBe("Sara Khan"),
            c => c.OldStatus.ShouldBe(AttendanceStatus.Present),
            c => c.NewStatus.ShouldBe(AttendanceStatus.Absent),
            c => c.Reason.ShouldBe("Confirmed by the parent"));
    }

    [Test]
    public async Task ShouldLockTheRegisterAgainstTeachersUntilItIsUnlocked()
    {
        var setUp = await SetUpClassAsync("Register Lock", "register-lock.localhost");
        var registerId = await TestApp.SendAsync<Guid>(new SaveDailyRegisterCommand
        {
            CourseId = setUp.CourseId,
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
            CourseId = setUp.CourseId,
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
            CourseId = setUp.CourseId,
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
            CourseId = setUp.CourseId,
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

        var history = await TestApp.SendAsync<IReadOnlyList<AttendanceLockChangeDto>>(new GetAttendanceLockHistoryQuery { CourseId = setUp.CourseId });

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
        CourseId = setUp.CourseId,
        Date = date,
        Marks =
        [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
        ],
    });

    private static async Task<Class> SetUpClassAsync(string name, string domain, ModuleCode[]? modules = null, bool withDataLocks = false)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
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

        return new Class(school, course.PublicId, offering.PublicId, ali, sara, zain, campusId, new TeacherRef(teacher.Id, teacher.PublicId));
    }

    private static async Task SaveAllPresentAsync(Class setUp, DateOnly date) =>
        await SaveMarksAsync(setUp, date, [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Present, null),
        ]);

    private static async Task SaveMarksAsync(Class setUp, DateOnly date, IReadOnlyList<AttendanceMarkInput> marks) =>
        await TestApp.SendAsync(new SaveDailyRegisterCommand { CourseId = setUp.CourseId, Date = date, Marks = marks });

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
    private static async Task MakeTeacherAccountAsync(Class setUp, string email, bool campusAssigned)
    {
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
            context.UserCampuses.Add(UserCampus.Create(schoolId, setUp.Teacher.PersonId, setUp.CampusId));
        }

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = setUp.Teacher.PersonId;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> CreateOtherTeachersCourseAsync(Class setUp)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var other = UserDetails.Create(setUp.School.Id, "Other", null, "Teacher", UserType.Teacher, null);
        context.UserDetails.Add(other);
        await context.SaveChangesAsync();
        var course = Course.Create(setUp.School.Id, await context.ClassOfferings.Where(o => o.PublicId == setUp.ClassOfferingId).Select(o => o.Id).SingleAsync(), "Science", other.Id, setUp.CampusId);
        context.Courses.Add(course);
        await context.SaveChangesAsync();
        return course.PublicId;
    }
}
