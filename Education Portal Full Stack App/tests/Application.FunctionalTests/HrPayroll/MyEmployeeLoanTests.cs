using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Users;
using EducationPortal.Application.HrPayroll.Commands.RequestEmployeeLoan;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetMyEmployeeLoans;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// A person's own loans (EDP-58, self-service): only the signed-in person's rows, nothing from another school, refused when
/// the HR and payroll module is off. Also checks that the change audit of a loan never holds the reason.
/// </summary>
public class MyEmployeeLoanTests : TestBase
{
    private static readonly string Password = TestApp.AdministratorPassword;

    [Test]
    public async Task ShouldShowOnlyTheSignedInPersonsOwnLoansAndAuditThemWithoutTheReason()
    {
        var school = await TestApp.AddSchoolAsync("My Loans", "my-loans.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        var adminId = await TestApp.RunAsUserAsync(school.Id, "admin@my-loans.localhost", Password, [Roles.Administrator]);
        var campus = await StaffRecordLookup.MainCampusPublicIdAsync(school.Id);
        var alia = await PersonAccountFixtures.AddPersonAsync(school.Id, "Alia", "+923001230200");
        var bilal = await PersonAccountFixtures.AddPersonAsync(school.Id, "Bilal", "+923001230201");
        var aliaPublic = await StaffRecordLookup.PublicIdAsync(school.Id, alia);
        var bilalPublic = await StaffRecordLookup.PublicIdAsync(school.Id, bilal);
        var aliaAccount = await TestApp.RunAsUserAsync(school.Id, "alia@my-loans.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("alia@my-loans.localhost", alia);

        TestApp.RunAsExistingUser(school.Id, adminId, [Roles.Administrator]);
        var own = await RequestAsync(aliaPublic, campus, "Private medical reason.");
        await RequestAsync(bilalPublic, campus, "Another private reason.");

        TestApp.RunAsExistingUser(school.Id, aliaAccount, []);
        var mine = await TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetMyEmployeeLoansQuery());

        mine.ShouldHaveSingleItem().Id.ShouldBe(own);
        var changes = await LoanChangesAsync(school.Id, own);
        changes.ShouldNotBeEmpty();
        changes.ShouldAllBe(c => !c.Contains("Private medical reason."));
    }

    [Test]
    public async Task ShouldShowNothingToAnAccountOfAnotherSchool()
    {
        var one = await TestApp.AddSchoolAsync("My Loans One", "my-loans-one.localhost");
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.HrPayroll]);
        var two = await TestApp.AddSchoolAsync("My Loans Two", "my-loans-two.localhost");
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(two.Id, "admin@my-loans-two.localhost", Password, [Roles.Administrator]);
        var campus = await StaffRecordLookup.MainCampusPublicIdAsync(two.Id);
        var person = await PersonAccountFixtures.AddPersonAsync(two.Id, "Omar", "+923001230202");
        await RequestAsync(await StaffRecordLookup.PublicIdAsync(two.Id, person), campus, "Books.");

        await TestApp.RunAsUserAsync(one.Id, "user@my-loans-one.localhost", Password, []);
        var mine = await TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetMyEmployeeLoansQuery());

        mine.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseOwnLoansWhenTheHrPayrollModuleIsNotEnabled()
    {
        var school = await TestApp.AddSchoolAsync("My Loans Off", "my-loans-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "user@my-loans-off.localhost", Password, []);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetMyEmployeeLoansQuery()));
    }

    private static async Task<Guid> RequestAsync(Guid staff, Guid campus, string reason) =>
        await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand
        {
            StaffId = staff,
            CampusId = campus,
            Principal = 200m,
            InstallmentCount = 2,
            StartRecoveryMonth = new DateOnly(2027, 2, 1),
            Reason = reason,
        });

    private static async Task<List<string>> LoanChangesAsync(int schoolId, Guid loan)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.ChangeAuditEntries.AsNoTracking()
            .Where(a => a.SchoolId == schoolId && a.EntityType == nameof(EmployeeLoan) && a.EntityId == loan)
            .Select(a => a.Changes)
            .ToListAsync();
    }
}
