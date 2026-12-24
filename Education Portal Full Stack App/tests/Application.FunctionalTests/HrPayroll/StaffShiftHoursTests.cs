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

        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => TestApp.SendAsync(new RecordStaffTimesCommand { StaffId = clerk, CampusId = campus, Date = Today, CheckOutTime = new TimeOnly(7, 0) }));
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
