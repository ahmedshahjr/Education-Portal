using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Users;
using EducationPortal.Application.HrPayroll.Commands.SetLeaveAllowance;
using EducationPortal.Application.HrPayroll.Queries.GetLeaveBalance;
using EducationPortal.Application.HrPayroll.Queries.GetMyLeaveBalance;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// The signed-in person's own leave balance (EDP-63, Self-Service). The staff member comes from the signed-in account, so one
/// teacher never reads another teacher's balance, and an account with no linked staff record sees nothing.
/// </summary>
public class MyLeaveBalanceTests : TestBase
{
    private static string Password => TestApp.AdministratorPassword;

    private static int CurrentYear => DateTime.UtcNow.Year;

    [Test]
    public async Task ShouldShowOnlyTheSignedInTeachersOwnBalance()
    {
        var school = await TestApp.AddSchoolAsync("My Balance", "my-balance.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        var adminId = await TestApp.RunAsUserAsync(school.Id, "admin@my-balance.localhost", Password, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        var teacherA = await PersonAccountFixtures.AddPersonAsync(school.Id, "Alia", "+923001230000");
        var teacherB = await PersonAccountFixtures.AddPersonAsync(school.Id, "Bilal", "+923001230001");
        var teacherAPublic = await PublicIdAsync(school.Id, teacherA);
        var teacherBPublic = await PublicIdAsync(school.Id, teacherB);
        var aliaId = await TestApp.RunAsUserAsync(school.Id, "alia@my-balance.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("alia@my-balance.localhost", teacherA);
        await TestApp.RunAsUserAsync(school.Id, "bilal@my-balance.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("bilal@my-balance.localhost", teacherB);

        TestApp.RunAsExistingUser(school.Id, adminId, [Roles.Administrator]);
        await TestApp.SendAsync<Guid>(new SetLeaveAllowanceCommand { StaffId = teacherAPublic, CampusId = campus, Type = LeaveType.Annual, Year = CurrentYear, Days = 20 });
        await TestApp.SendAsync<Guid>(new SetLeaveAllowanceCommand { StaffId = teacherBPublic, CampusId = campus, Type = LeaveType.Annual, Year = CurrentYear, Days = 5 });

        TestApp.RunAsExistingUser(school.Id, aliaId, []);
        var mine = await TestApp.SendAsync<IReadOnlyList<LeaveBalanceDto>>(new GetMyLeaveBalanceQuery { Year = CurrentYear });

        mine.Single(b => b.Type == LeaveType.Annual).Allowance.ShouldBe(20);
        mine.ShouldNotContain(b => b.Allowance == 5);
    }

    [Test]
    public async Task ShouldShowNothingForAnAccountWithNoLinkedStaffRecord()
    {
        var school = await TestApp.AddSchoolAsync("My Balance None", "my-balance-none.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@my-balance-none.localhost", Password, [Roles.Administrator]);

        TestApp.UseTenant(school.Id);
        var mine = await TestApp.SendAsync<IReadOnlyList<LeaveBalanceDto>>(new GetMyLeaveBalanceQuery { Year = CurrentYear });

        mine.ShouldBeEmpty();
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
