using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Users;
using EducationPortal.Application.HrPayroll.Commands.ApplyLeave;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffAttendance;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetMyLeaveApplications;
using EducationPortal.Application.HrPayroll.Queries.GetMyStaffAttendance;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// The signed-in person's own attendance days and leave history (EDP-18, Self-Service). The staff member comes from the
/// signed-in account, so one teacher never reads another teacher's rows, and an account with no linked staff record sees nothing.
/// </summary>
public class MySelfServiceTests : TestBase
{
    private static string Password => TestApp.AdministratorPassword;

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Test]
    public async Task ShouldShowOnlyTheSignedInTeachersOwnAttendanceDays()
    {
        var school = await TestApp.AddSchoolAsync("My Attendance", "my-attendance.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        var adminId = await TestApp.RunAsUserAsync(school.Id, "admin@my-attendance.localhost", Password, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        var teacherA = await PersonAccountFixtures.AddPersonAsync(school.Id, "Alia", "+923001230100");
        var teacherB = await PersonAccountFixtures.AddPersonAsync(school.Id, "Bilal", "+923001230101");
        var teacherAPublic = await PublicIdAsync(school.Id, teacherA);
        var teacherBPublic = await PublicIdAsync(school.Id, teacherB);
        var aliaId = await TestApp.RunAsUserAsync(school.Id, "alia@my-attendance.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("alia@my-attendance.localhost", teacherA);
        await TestApp.RunAsUserAsync(school.Id, "bilal@my-attendance.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("bilal@my-attendance.localhost", teacherB);

        TestApp.RunAsExistingUser(school.Id, adminId, [Roles.Administrator]);
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacherAPublic, CampusId = campus, Date = Today.AddDays(-1), Status = StaffAttendanceStatus.Present });
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = teacherBPublic, CampusId = campus, Date = Today.AddDays(-1), Status = StaffAttendanceStatus.Absent });

        TestApp.RunAsExistingUser(school.Id, aliaId, []);
        var mine = await TestApp.SendAsync<IReadOnlyList<MyStaffAttendanceDayDto>>(new GetMyStaffAttendanceQuery { From = Today.AddDays(-7), To = Today });

        mine.ShouldHaveSingleItem().Status.ShouldBe(StaffAttendanceStatus.Present);
    }

    [Test]
    public async Task ShouldShowOnlyTheSignedInTeachersOwnLeaveHistory()
    {
        var school = await TestApp.AddSchoolAsync("My Leave History", "my-leave-history.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        var adminId = await TestApp.RunAsUserAsync(school.Id, "admin@my-leave-history.localhost", Password, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        var teacherA = await PersonAccountFixtures.AddPersonAsync(school.Id, "Hina", "+923001230110");
        var teacherB = await PersonAccountFixtures.AddPersonAsync(school.Id, "Nida", "+923001230111");
        var teacherAPublic = await PublicIdAsync(school.Id, teacherA);
        var teacherBPublic = await PublicIdAsync(school.Id, teacherB);
        var hinaId = await TestApp.RunAsUserAsync(school.Id, "hina@my-leave-history.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("hina@my-leave-history.localhost", teacherA);
        await TestApp.RunAsUserAsync(school.Id, "nida@my-leave-history.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("nida@my-leave-history.localhost", teacherB);

        TestApp.RunAsExistingUser(school.Id, adminId, [Roles.Administrator]);
        await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacherAPublic, CampusId = campus, Type = LeaveType.Sick, StartDate = Today.AddDays(40), EndDate = Today.AddDays(40), Reason = "Fever." });
        await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacherBPublic, CampusId = campus, Type = LeaveType.Casual, StartDate = Today.AddDays(41), EndDate = Today.AddDays(41), Reason = "Errand." });

        TestApp.RunAsExistingUser(school.Id, hinaId, []);
        var mine = await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetMyLeaveApplicationsQuery());

        var row = mine.ShouldHaveSingleItem();
        row.Type.ShouldBe(LeaveType.Sick);
        row.StaffName.ShouldBe("Hina Khan");
        row.Status.ShouldBe(LeaveStatus.Pending);
    }

    [Test]
    public async Task ShouldShowNothingForAnAccountWithNoLinkedStaffRecord()
    {
        var school = await TestApp.AddSchoolAsync("My Self None", "my-self-none.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@my-self-none.localhost", Password, [Roles.Administrator]);

        TestApp.UseTenant(school.Id);
        (await TestApp.SendAsync<IReadOnlyList<MyStaffAttendanceDayDto>>(new GetMyStaffAttendanceQuery { From = Today.AddDays(-7), To = Today })).ShouldBeEmpty();
        (await TestApp.SendAsync<IReadOnlyList<LeaveApplicationDto>>(new GetMyLeaveApplicationsQuery())).ShouldBeEmpty();
    }

    private static async Task<Guid> PublicIdAsync(int schoolId, int personId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.UserDetails.Where(u => u.SchoolId == schoolId && u.Id == personId).Select(u => u.PublicId).SingleAsync();
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
