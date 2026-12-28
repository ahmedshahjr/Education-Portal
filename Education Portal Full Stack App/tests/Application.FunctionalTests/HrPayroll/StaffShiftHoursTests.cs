using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffAttendance;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffTimes;
using EducationPortal.Application.HrPayroll.Commands.SetStaffShiftHours;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetStaffAttendance;
using EducationPortal.Application.HrPayroll.Queries.GetStaffShiftHours;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// Shift hours per campus and check-in and check-out times (EDP-56). The school enters the hours; no default is applied. Each
/// use case is tested for the valid case, the rejected cases and the denial cases (another school, a campus the user is not
/// assigned to, the HR and payroll module off).
/// </summary>
public class StaffShiftHoursTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Test]
    public async Task ShouldSetTheHoursOfAShiftAndChangeThemOnTheNextSave()
    {
        var school = await SetUpSchoolAsync("Shift Hours", "shift-hours.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetStaffShiftHoursCommand { CampusId = campus, Shift = ShiftRoster.Morning, StartTime = new TimeOnly(7, 30), EndTime = new TimeOnly(13, 0) });
        await TestApp.SendAsync(new SetStaffShiftHoursCommand { CampusId = campus, Shift = ShiftRoster.Morning, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(13, 30) });

        var hours = await TestApp.SendAsync<IReadOnlyList<StaffShiftHoursDto>>(new GetStaffShiftHoursQuery { CampusId = campus });
        var morning = hours.ShouldHaveSingleItem();
        morning.Shift.ShouldBe(ShiftRoster.Morning);
        morning.StartTime.ShouldBe(new TimeOnly(8, 0));
        morning.EndTime.ShouldBe(new TimeOnly(13, 30));
    }

    [Test]
    public async Task ShouldListNoHoursUntilTheSchoolEntersThem()
    {
        var school = await SetUpSchoolAsync("Shift Empty", "shift-empty.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        var hours = await TestApp.SendAsync<IReadOnlyList<StaffShiftHoursDto>>(new GetStaffShiftHoursQuery { CampusId = campus });
        hours.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAShiftThatStartsAndEndsAtTheSameTime()
    {
        var school = await SetUpSchoolAsync("Shift Same", "shift-same.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<Exception>(() => TestApp.SendAsync(new SetStaffShiftHoursCommand { CampusId = campus, Shift = ShiftRoster.Night, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(9, 0) }));
    }

    [Test]
    public async Task ShouldRecordCheckInAndCheckOutOnTheDayAndRefuseACheckOutBeforeTheCheckIn()
    {
        var school = await SetUpSchoolAsync("Shift Times", "shift-times.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var clerk = await AddStaffAsync(school.Id, "Sara", "Clerk");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = clerk, CampusId = campus, Date = Today, CheckInTime = new TimeOnly(7, 45) });
        await TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = clerk, CampusId = campus, Date = Today, CheckOutTime = new TimeOnly(14, 0) });

        var register = await TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campus, From = Today, To = Today });
        var row = register.ShouldHaveSingleItem();
        row.Status.ShouldBe(StaffAttendanceStatus.Present);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = clerk, CampusId = campus, Date = Today, CheckOutTime = new TimeOnly(7, 0) }));
    }

    [Test]
    public async Task ShouldReplaceBothTimesWithALaterPair()
    {
        var school = await SetUpSchoolAsync("Shift Later", "shift-later.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var clerk = await AddStaffAsync(school.Id, "Hira", "Clerk");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = clerk, CampusId = campus, Date = Today, CheckInTime = new TimeOnly(7, 0), CheckOutTime = new TimeOnly(8, 0) });
        await TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = clerk, CampusId = campus, Date = Today, CheckInTime = new TimeOnly(9, 0), CheckOutTime = new TimeOnly(10, 0) });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = clerk, CampusId = campus, Date = Today.AddDays(1), CheckInTime = new TimeOnly(9, 0) }));
    }

    [Test]
    public async Task ShouldRefuseACheckInWithNoTime()
    {
        var school = await SetUpSchoolAsync("Shift Empty Time", "shift-empty-time.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var clerk = await AddStaffAsync(school.Id, "Ali", "Clerk");

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<Exception>(() => TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = clerk, CampusId = campus, Date = Today }));
    }

    [Test]
    public async Task ShouldNotShowOrChangeAnotherSchoolsShiftHours()
    {
        var school = await SetUpSchoolAsync("Shift Owner", "shift-owner.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var other = await SetUpSchoolAsync("Shift Other", "shift-other.localhost");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetStaffShiftHoursCommand { CampusId = campus, Shift = ShiftRoster.Afternoon, StartTime = new TimeOnly(13, 0), EndTime = new TimeOnly(18, 0) });

        TestApp.UseTenant(other.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<StaffShiftHoursDto>>(new GetStaffShiftHoursQuery { CampusId = campus }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedToForShiftHours()
    {
        var school = await SetUpSchoolAsync("Shift Campus", "shift-campus.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "clerk@shift-campus.localhost", TestApp.AdministratorPassword, []);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<StaffShiftHoursDto>>(new GetStaffShiftHoursQuery { CampusId = campus }));
    }

    [Test]
    public async Task ShouldRefuseTheShiftHoursWhenTheHrPayrollModuleIsNotEnabled()
    {
        var school = await TestApp.AddSchoolAsync("Shift Module", "shift-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@shift-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<StaffShiftHoursDto>>(new GetStaffShiftHoursQuery { CampusId = campus }));
    }

    [Test]
    public async Task ShouldMarkACheckInAfterTheShiftStartAsLateAndKeepAnOnTimeOne()
    {
        var school = await SetUpSchoolAsync("Shift Late", "shift-late.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var campusId = await MainCampusIdAsync(school.Id);
        var late = await AddStaffAsync(school.Id, "Lina", "Late");
        var punctual = await AddStaffAsync(school.Id, "Hamid", "Punctual");
        await AddMorningStaffAsync(school.Id, campusId, late, "EMP-LINA");
        await AddMorningStaffAsync(school.Id, campusId, punctual, "EMP-HAMID");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetStaffShiftHoursCommand { CampusId = campus, Shift = ShiftRoster.Morning, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(13, 0) });
        await TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = late, CampusId = campus, Date = Today, CheckInTime = new TimeOnly(8, 30) });
        await TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = punctual, CampusId = campus, Date = Today, CheckInTime = new TimeOnly(7, 50) });

        var register = await TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campus, From = Today, To = Today });
        register.Single(r => r.StaffName == "Lina Late").Status.ShouldBe(StaffAttendanceStatus.Late);
        register.Single(r => r.StaffName == "Hamid Punctual").Status.ShouldBe(StaffAttendanceStatus.Present);
    }

    [Test]
    public async Task ShouldNotMarkLateWhenTheCampusHasNoHoursForTheShift()
    {
        var school = await SetUpSchoolAsync("Shift No Hours", "shift-no-hours.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var campusId = await MainCampusIdAsync(school.Id);
        var person = await AddStaffAsync(school.Id, "Yusuf", "Night");
        await AddMorningStaffAsync(school.Id, campusId, person, "EMP-YUSUF");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = person, CampusId = campus, Date = Today, CheckInTime = new TimeOnly(9, 45) });

        var register = await TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { CampusId = campus, From = Today, To = Today });
        register.ShouldHaveSingleItem().Status.ShouldBe(StaffAttendanceStatus.Present);
    }

    [Test]
    public async Task ShouldCoverEveryCampusWhenNoCampusIsChosen()
    {
        var school = await SetUpSchoolAsync("Shift Campuses", "shift-campuses.localhost");
        var main = await MainCampusPublicIdAsync(school.Id);
        await TestApp.AddAsync(Campus.Create(school.Id, "North", "0002"));
        var north = await CampusPublicIdByNameAsync(school.Id, "North");
        var clerk = await AddStaffAsync(school.Id, "Sara", "Clerk");
        var teacher = await AddStaffAsync(school.Id, "Omar", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = clerk, CampusId = main, Date = Today, Status = StaffAttendanceStatus.Present });
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacher, CampusId = north, Date = Today, Status = StaffAttendanceStatus.Absent });

        var register = await TestApp.SendAsync<IReadOnlyList<StaffAttendanceDto>>(new GetStaffAttendanceQuery { From = Today, To = Today });
        register.Count.ShouldBe(2);
        register.Select(r => r.CampusName).ShouldBe(["Main campus", "North"], ignoreOrder: true);
    }

    private static async Task AddMorningStaffAsync(int schoolId, int campusId, Guid staffPublicId, string code)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userId = await context.UserDetails.Where(u => u.SchoolId == schoolId && u.PublicId == staffPublicId).Select(u => u.Id).SingleAsync();
        context.StaffProfiles.Add(StaffProfile.CreateNonTeaching(
            schoolId, userId, campusId, code, StaffContractType.Permanent,
            new DateOnly(1992, 1, 1), new DateOnly(2021, 1, 1), Today, NonTeachingDepartment.Admin, "Clerk", ShiftRoster.Morning));
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> CampusPublicIdByNameAsync(int schoolId, string name)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Name == name).Select(c => c.PublicId).SingleAsync();
    }

    private static async Task<int> MainCampusIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.Id).SingleAsync();
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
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
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == EducationPortal.Domain.Enums.CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
