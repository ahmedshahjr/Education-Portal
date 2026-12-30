using System.Net;
using EducationPortal.Application.Audit.Common;
using EducationPortal.Application.Audit.Queries.GetChangeAudit;
using EducationPortal.Application.HrPayroll.Commands.SaveStaffRegister;
using EducationPortal.Application.HrPayroll.Queries.GetStaffRoster;
using EducationPortal.Application.Users.Commands.DeleteUserDetails;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffTimes;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffAttendance;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetStaffAttendance;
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

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// Staff attendance register (EDP-56): one row per person and day, a second record for the same day corrects it, no future
/// dates, a register range of at most 62 days. Each use case is tested for the valid case, the rejected cases and the denial
/// cases (another school, a campus the user is not assigned to, the HR and payroll module off).
/// </summary>
public class StaffAttendanceTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Test]
    public async Task ShouldRecordAMarkAndCorrectTheSameDayInsteadOfAddingARow()
    {
        var school = await SetUpSchoolAsync("Attendance One", "attendance-one.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Nadia", "Teacher");

        TestApp.UseTenant(school.Id);
        var first = await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Absent });
        var corrected = await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Present, Remarks = "Came in late, checked by HR." });

        corrected.ShouldBe(first);
        var register = await TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campus, From = Today.AddDays(-1), To = Today });
        var row = register.ShouldHaveSingleItem();
        row.StaffName.ShouldBe("Nadia Teacher");
        row.Status.ShouldBe(StaffAttendanceStatus.Present);
        row.Remarks.ShouldBe("Came in late, checked by HR.");
    }

    [Test]
    public async Task ShouldReturnTheCheckInCheckOutTimesAndEmployeeCodeInTheRegister()
    {
        var school = await SetUpSchoolAsync("Attendance Times", "attendance-times.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Omar", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new OnboardStaffCommand
        {
            UserDetailsId = teacher,
            CampusId = campus,
            Track = StaffTrack.NonTeaching,
            ContractType = StaffContractType.Permanent,
            DateOfBirth = new DateOnly(1990, 5, 1),
            JoiningDate = new DateOnly(2026, 8, 1),
            Department = NonTeachingDepartment.Admin,
            Designation = "Front Office",
            ShiftRoster = ShiftRoster.Morning,
        });
        await TestApp.SendAsync(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Present });
        await TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = teacher, CampusId = campus, Date = Today, CheckInTime = new TimeOnly(8, 5), CheckOutTime = new TimeOnly(14, 30) });

        var register = await TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campus, From = Today, To = Today });
        var row = register.ShouldHaveSingleItem();
        row.CheckIn.ShouldBe(new TimeOnly(8, 5));
        row.CheckOut.ShouldBe(new TimeOnly(14, 30));
        row.EmployeeCode.ShouldNotBeNullOrWhiteSpace();
    }

    [Test]
    public async Task ShouldRefuseAFutureDate()
    {
        var school = await SetUpSchoolAsync("Attendance Future", "attendance-future.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Omar", "Teacher");

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand
        {
            StaffId = teacher,
            CampusId = campus,
            Date = Today.AddDays(1),
            Status = StaffAttendanceStatus.Present,
        }));
    }

    [Test]
    public async Task ShouldTakeTheSchoolsOwnDayAsTodayNotTheUtcDay()
    {
        // UTC+14: for most of the day this school is already on tomorrow's UTC date.
        var country = await TestApp.AddCountryAsync("ZW", "Far East Staff", ["en"], "en", "Pacific/Kiritimati", "USD");
        var school = await TestApp.AddSchoolAsync("Attendance Zone", "attendance-zone.localhost", country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@attendance-zone.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Omar", "Teacher");
        var schoolToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Pacific/Kiritimati"));
        TestApp.UseTenant(school.Id);

        RecordStaffAttendanceCommand Mark(DateOnly date) => new()
        {
            StaffId = teacher,
            CampusId = campus,
            Date = date,
            Status = StaffAttendanceStatus.Present,
        };

        await TestApp.SendAsync<Guid>(Mark(schoolToday));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(Mark(schoolToday.AddDays(1))));
    }

    [Test]
    public async Task ShouldRefuseARegisterRangeLongerThan62Days()
    {
        var school = await SetUpSchoolAsync("Attendance Range", "attendance-range.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery
        {
            CampusId = campus,
            From = Today.AddDays(-63),
            To = Today,
        }));
    }

    [Test]
    public async Task ShouldNotShowOrChangeAnotherSchoolsAttendance()
    {
        var one = await SetUpSchoolAsync("Attendance Isolation One", "attendance-iso-one.localhost");
        var two = await SetUpSchoolAsync("Attendance Isolation Two", "attendance-iso-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        var staffOfTwo = await AddStaffAsync(two.Id, "Sara", "Other");

        TestApp.UseTenant(two.Id);
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = staffOfTwo, CampusId = campusOfTwo, Date = Today, Status = StaffAttendanceStatus.Present });

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campusOfTwo, From = Today, To = Today }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = staffOfTwo, CampusId = campusOfTwo, Date = Today, Status = StaffAttendanceStatus.Absent }));
    }

    [Test]
    public async Task ShouldRefuseAStaffMarkOnAClosedDayOfThePeriodLockAndAcceptALaterDay()
    {
        var school = await SetUpSchoolAsync("Attendance Locked", "attendance-locked.localhost", ModuleCode.DataLocks);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Omar", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = campus,
            Section = DataLockSection.HrStaffAttendanceAndLeaves,
            CutoffDate = Today.AddDays(-3),
        });

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = campus, Date = Today.AddDays(-3), Status = StaffAttendanceStatus.Absent }));
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = campus, Date = Today.AddDays(-2), Status = StaffAttendanceStatus.Present });
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Attendance Campus", "attendance-campus.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "clerk@attendance-campus.localhost", TestApp.AdministratorPassword, []);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campus, From = Today, To = Today }));
    }

    [Test]
    public async Task ShouldRefuseTheHrPayrollModuleWhenItIsNotEnabledForTheSchool()
    {
        var school = await TestApp.AddSchoolAsync("Attendance Module", "attendance-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@attendance-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campus, From = Today, To = Today }));
    }

    [Test]
    public async Task ShouldLetTheEditRightCorrectAMarkButNotRecordANewOne()
    {
        var school = await SetUpSchoolAsync("Attendance Edit", "attendance-edit.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var recorded = await AddStaffAsync(school.Id, "Nadia", "Teacher");
        var unrecorded = await AddStaffAsync(school.Id, "Omar", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = recorded, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Absent });

        var editor = await TestApp.RunAsUserAsync(school.Id, "editor@attendance-edit.localhost", TestApp.AdministratorPassword, []);
        await GiveHrRightsAsync(school.Id, editor, canCreate: false, canEdit: true, "Main campus");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = recorded, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Present, Remarks = "Checked by HR." });
        var register = await TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campus, From = Today, To = Today });
        register.ShouldHaveSingleItem().Status.ShouldBe(StaffAttendanceStatus.Present);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = unrecorded, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Present }));
    }

    [Test]
    public async Task ShouldShowOnlyTheCampusesTheUserMayViewWhenNoCampusIsChosen()
    {
        var school = await SetUpSchoolAsync("Attendance Partial", "attendance-partial.localhost");
        var main = await MainCampusPublicIdAsync(school.Id);
        await TestApp.AddAsync(Campus.Create(school.Id, "North", "0002"));
        var north = await CampusPublicIdByNameAsync(school.Id, "North");
        var clerk = await AddStaffAsync(school.Id, "Sara", "Clerk");
        var teacher = await AddStaffAsync(school.Id, "Omar", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = clerk, CampusId = main, Date = Today, Status = StaffAttendanceStatus.Present });
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = north, Date = Today, Status = StaffAttendanceStatus.Absent });

        // A viewer whose role covers every campus but who is assigned to the main campus only.
        var viewer = await TestApp.RunAsUserAsync(school.Id, "viewer@attendance-partial.localhost", TestApp.AdministratorPassword, []);
        await GiveHrRightsAsync(school.Id, viewer, canCreate: false, canEdit: false, "Main campus");

        TestApp.UseTenant(school.Id);
        var register = await TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { From = Today, To = Today });
        register.Select(r => r.CampusName).ShouldBe(["Main campus"]);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = north, From = Today, To = Today }));
    }

    [Test]
    public async Task ShouldReadTheRegisterWhenTheDaysAreSentAsDateTimes()
    {
        await SetUpSchoolAsync("Attendance Dates", "attendance-dates.localhost");
        using var session = TestHttp.CreateDevelopmentSession("attendance-dates.localhost");
        using var signIn = await session.SignInAsync("admin@attendance-dates.localhost", TestApp.AdministratorPassword);

        using var response = await session.GetAsync("/api/StaffAttendance?from=2026-12-01T00%3A00%3A00.000Z&to=2026-12-02");
        using var invalid = await session.GetAsync("/api/StaffAttendance?from=soon&to=2026-12-02");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        invalid.IsSuccessStatusCode.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldNotLetCheckTimesChangeAnotherCampusesRecordedDay()
    {
        var school = await SetUpSchoolAsync("Attendance Times", "attendance-times.localhost");
        var main = await MainCampusPublicIdAsync(school.Id);
        await TestApp.AddAsync(Campus.Create(school.Id, "North", "0002"));
        var north = await CampusPublicIdByNameAsync(school.Id, "North");
        var teacher = await AddStaffAsync(school.Id, "Omar", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = north, Date = Today, Status = StaffAttendanceStatus.Present });

        var clerk = await TestApp.RunAsUserAsync(school.Id, "clerk@attendance-times.localhost", TestApp.AdministratorPassword, []);
        await GiveHrRightsAsync(school.Id, clerk, canCreate: true, canEdit: true, "Main campus");

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = teacher, CampusId = main, Date = Today, CheckInTime = new TimeOnly(8, 0) }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = main, Date = Today, Status = StaffAttendanceStatus.Absent, Remarks = "Moved." }));
    }

    [Test]
    public async Task ShouldRefuseACorrectionWithoutRemarksAndRecordACorrectionInTheChangeAudit()
    {
        var school = await SetUpSchoolAsync("Attendance Audit", "attendance-audit.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Nadia", "Teacher");

        TestApp.UseTenant(school.Id);
        var mark = await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Absent });
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Present }));
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Present, Remarks = "Was ill in the morning." });

        var entries = await TestApp.SendAsync<IReadOnlyList<ChangeAuditDto>>(new GetChangeAuditQuery { EntityType = "StaffAttendance", EntityId = mark });
        entries.Count.ShouldBe(2);
        entries[0].Changes.ShouldContain("Status");
        entries[0].Changes.ShouldNotContain("Was ill");
    }

    [Test]
    public async Task ShouldKeepTheMarkOfADeletedStaffRecordWithoutANameOrId()
    {
        var school = await SetUpSchoolAsync("Attendance Left", "attendance-left.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Nadia", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Present });
        await TestApp.SendAsync(new DeleteUserDetailsCommand { Id = teacher });

        TestApp.UseTenant(school.Id);
        var register = await TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campus, From = Today, To = Today });
        var row = register.ShouldHaveSingleItem();
        row.StaffName.ShouldBeEmpty();
        row.StaffId.ShouldBe(Guid.Empty);
    }

    [Test]
    public async Task ShouldListTheUnmarkedStaffAndSaveTheirRegisterWithoutChangingRecordedMarks()
    {
        var school = await SetUpSchoolAsync("Attendance Roster", "attendance-roster.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var marked = await AddStaffAsync(school.Id, "Nadia", "Teacher");
        var unmarked = await AddStaffAsync(school.Id, "Omar", "Teacher");
        await OnboardAsync(school.Id, marked, campus);
        await OnboardAsync(school.Id, unmarked, campus);

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = marked, CampusId = campus, Date = Today, Status = StaffAttendanceStatus.Absent });
        var roster = await TestApp.SendAsync<IReadOnlyList<StaffRosterEntryDto>>(new GetStaffRosterQuery { CampusId = campus, Date = Today });
        roster.ShouldHaveSingleItem().StaffId.ShouldBe(unmarked);

        await TestApp.SendAsync(new SaveStaffRegisterCommand
        {
            CampusId = campus,
            Date = Today,
            Entries = [new StaffRegisterEntry(marked, StaffAttendanceStatus.Present), new StaffRegisterEntry(unmarked, StaffAttendanceStatus.Present)],
        });

        var register = await TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campus, From = Today, To = Today });
        register.Single(r => r.StaffId == marked).Status.ShouldBe(StaffAttendanceStatus.Absent);
        register.Single(r => r.StaffId == unmarked).Status.ShouldBe(StaffAttendanceStatus.Present);
        (await TestApp.SendAsync<IReadOnlyList<StaffRosterEntryDto>>(new GetStaffRosterQuery { CampusId = campus, Date = Today })).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheRosterAndRegisterForAnotherSchoolACampusNotAssignedAFutureDateAndAClosedDay()
    {
        var one = await SetUpSchoolAsync("Roster Iso One", "roster-one.localhost");
        var two = await SetUpSchoolAsync("Roster Iso Two", "roster-two.localhost", ModuleCode.DataLocks);
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        var staffOfTwo = await AddStaffAsync(two.Id, "Sara", "Other");
        await OnboardAsync(two.Id, staffOfTwo, campusOfTwo);
        var entries = new[] { new StaffRegisterEntry(staffOfTwo, StaffAttendanceStatus.Present) };

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<StaffRosterEntryDto>>(new GetStaffRosterQuery { CampusId = campusOfTwo, Date = Today }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new SaveStaffRegisterCommand { CampusId = campusOfTwo, Date = Today, Entries = entries }));

        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new SaveStaffRegisterCommand { CampusId = campusOfTwo, Date = Today.AddDays(1), Entries = entries }));
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campusOfTwo, Section = DataLockSection.HrStaffAttendanceAndLeaves, CutoffDate = Today.AddDays(-3) });
        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new SaveStaffRegisterCommand { CampusId = campusOfTwo, Date = Today.AddDays(-3), Entries = entries }));

        await TestApp.RunAsUserAsync(two.Id, "clerk@roster-two.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<StaffRosterEntryDto>>(new GetStaffRosterQuery { CampusId = campusOfTwo, Date = Today }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SaveStaffRegisterCommand { CampusId = campusOfTwo, Date = Today, Entries = entries }));
    }

    [Test]
    public async Task ShouldRefuseTheRosterWhenTheHrPayrollModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Roster Module", "roster-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@roster-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<StaffRosterEntryDto>>(new GetStaffRosterQuery { CampusId = campus, Date = Today }));
    }

    private static async Task OnboardAsync(int schoolId, Guid staffId, Guid campusId)
    {
        TestApp.UseTenant(schoolId);
        await TestApp.SendAsync<Guid>(new OnboardStaffCommand
        {
            UserDetailsId = staffId,
            CampusId = campusId,
            Track = StaffTrack.NonTeaching,
            ContractType = StaffContractType.Permanent,
            DateOfBirth = new DateOnly(1990, 5, 1),
            JoiningDate = new DateOnly(2026, 8, 1),
            Department = NonTeachingDepartment.Admin,
            Designation = "Front Office",
            ShiftRoster = ShiftRoster.Morning,
        });
    }

    /// <summary>Gives the account the HR and payroll View right on every campus, with the Create and Edit rights as asked, makes it a person of the school and assigns the named campuses.</summary>
    private static async Task GiveHrRightsAsync(int schoolId, string userId, bool canCreate, bool canEdit, params string[] assignedCampusNames)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "HR rights");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.HrPayroll);
        var anchor = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, anchor, allCampuses: true, canView: true, canCreate, canEdit, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Hr", null, "Staff", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        foreach (var name in assignedCampusNames)
        {
            var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Name == name);
            context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));
        }

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> CampusPublicIdByNameAsync(int schoolId, string name)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Name == name).Select(c => c.PublicId).SingleAsync();
    }

    /// <summary>Creates a school with the HR and payroll module and an administrator.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain, params ModuleCode[] extraModules)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll, .. extraModules]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<Guid> AddStaffAsync(int schoolId, string firstName, string lastName)
    {
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = UserType.Teacher });
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }

    private static async Task<int> MainCampusIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.Id).SingleAsync();
    }

    private static async Task<int> UserIdAsync(int schoolId, Guid publicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.UserDetails.Where(u => u.SchoolId == schoolId && u.PublicId == publicId).Select(u => u.Id).SingleAsync();
    }
}
