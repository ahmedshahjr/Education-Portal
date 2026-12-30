using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.ExitClearances.Commands.StartExitClearance;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Users;
using EducationPortal.Application.HrPayroll.Commands.DecideEmployeeLoan;
using EducationPortal.Application.HrPayroll.Commands.RequestEmployeeLoan;
using EducationPortal.Application.HrPayroll.Commands.SettleEmployeeLoan;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetEmployeeLoans;
using EducationPortal.Application.HrPayroll.Queries.GetMyEmployeeLoans;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// Early settlement and final-exit deduction of a loan (EDP-58, rule 6): the valid cases, the refused cases and the denial
/// cases (another school, a user without the right, the HR and payroll module off).
/// </summary>
public class EmployeeLoanSettlementTests : TestBase
{
    private static readonly string Password = TestApp.AdministratorPassword;
    private static readonly DateOnly SettledOn = new(2026, 1, 15);

    [Test]
    public async Task ShouldSettleAnActiveLoanAsAnAdjustmentAndKeepItsInstalments()
    {
        var loan = await ActiveLoanAsync("loan-settle.localhost");

        await TestApp.SendAsync(Settle(loan.LoanId));

        var row = (await LoansAsync(loan.Campus)).ShouldHaveSingleItem();
        row.Status.ShouldBe(EmployeeLoanStatus.Settled);
        row.RemainingBalance.ShouldBe(0m);
        row.Installments.Count.ShouldBe(2);
        row.Installments.Any(i => i.IsRecovered).ShouldBeFalse();
        row.Adjustment.ShouldBe(new EmployeeLoanAdjustmentDto(EmployeeLoanAdjustmentType.EarlySettlement, 200m, SettledOn, "Receipt 12"));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Settle(loan.LoanId)));
    }

    [Test]
    public async Task ShouldHideTheNoteFromTheBorrower()
    {
        var loan = await ActiveLoanAsync("loan-settle-own.localhost");
        await TestApp.SendAsync(Settle(loan.LoanId));
        var account = await TestApp.RunAsUserAsync(loan.SchoolId, "borrower@loan-settle-own.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("borrower@loan-settle-own.localhost", loan.PersonId);

        TestApp.RunAsExistingUser(loan.SchoolId, account, []);
        var mine = await TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetMyEmployeeLoansQuery());

        mine.ShouldHaveSingleItem().Adjustment!.Note.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseTheRequesterAndTheBorrower()
    {
        var loan = await ActiveLoanAsync("loan-settle-sod.localhost");

        TestApp.RunAsExistingUser(loan.SchoolId, loan.RequesterId, [Roles.Administrator]);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Settle(loan.LoanId)));

        await TestApp.RunAsUserAsync(loan.SchoolId, "borrower@loan-settle-sod.localhost", Password, [Roles.Administrator]);
        await PersonAccountFixtures.LinkAccountAsync("borrower@loan-settle-sod.localhost", loan.PersonId);
        TestApp.UseTenant(loan.SchoolId);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Settle(loan.LoanId)));
    }

    [Test]
    public async Task ShouldRefuseAFutureDateAMissingNoteAndAPendingLoan()
    {
        var loan = await ActiveLoanAsync("loan-settle-input.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Settle(loan.LoanId) with { SettledOn = new DateOnly(2999, 1, 1) }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Settle(loan.LoanId) with { Note = " " }));

        var other = await AddPersonAsync(loan.SchoolId, "Pending", "+923001230311");
        var pending = await RequestAsync(other.Public, loan.Campus);
        await RunAsApproverAsync(loan.SchoolId, "second@loan-settle-input.localhost");
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Settle(pending)));
    }

    [Test]
    public async Task ShouldAllowAFinalExitDeductionOnlyOnceTheExitClearanceStarted()
    {
        var loan = await ActiveLoanAsync("loan-settle-exit.localhost");
        var deduction = Settle(loan.LoanId) with { Type = EmployeeLoanAdjustmentType.FinalExitDeduction };
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(deduction));

        await TestApp.SendAsync<Guid>(new StartExitClearanceCommand
        {
            CampusId = loan.Campus,
            StaffId = loan.PersonPublicId,
            Type = ExitType.Resignation,
            ExitDate = SettledOn,
            Reason = "Moving away",
        });
        await TestApp.SendAsync(deduction);

        (await LoansAsync(loan.Campus)).ShouldHaveSingleItem().Adjustment!.Type.ShouldBe(EmployeeLoanAdjustmentType.FinalExitDeduction);
    }

    [Test]
    public async Task ShouldRefuseAnotherSchoolAndAUserWithoutTheRight()
    {
        var loan = await ActiveLoanAsync("loan-settle-deny.localhost");

        await TestApp.RunAsUserAsync(loan.SchoolId, "clerk@loan-settle-deny.localhost", Password, []);
        TestApp.UseTenant(loan.SchoolId);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(Settle(loan.LoanId)));

        var other = await SetUpSchoolAsync("loan-settle-other.localhost");
        await RunAsApproverAsync(other.Id, "admin@loan-settle-other.localhost");
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(Settle(loan.LoanId)));
    }

    [Test]
    public async Task ShouldRefuseASettlementWhenTheHrPayrollModuleIsNotEnabled()
    {
        var school = await TestApp.AddSchoolAsync("Settle Module Off", "loan-settle-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@loan-settle-off.localhost", Password, [Roles.Administrator]);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(Settle(Guid.NewGuid())));
    }

    private static SettleEmployeeLoanCommand Settle(Guid loan) => new()
    {
        LoanId = loan,
        Type = EmployeeLoanAdjustmentType.EarlySettlement,
        SettledOn = SettledOn,
        Note = "Receipt 12",
    };

    /// <summary>A loan of 200 in two instalments, requested by one administrator and approved by the one now signed in.</summary>
    private static async Task<Loan> ActiveLoanAsync(string domain)
    {
        var school = await SetUpSchoolAsync(domain);
        var requester = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", Password, [Roles.Administrator]);
        var campus = await StaffRecordLookup.MainCampusPublicIdAsync(school.Id);
        var person = await AddPersonAsync(school.Id, "Borrower", "+923001230310");
        TestApp.RunAsExistingUser(school.Id, requester, [Roles.Administrator]);
        var loan = await RequestAsync(person.Public, campus);
        await RunAsApproverAsync(school.Id, $"approver@{domain}");
        await TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = true });
        return new Loan(school.Id, campus, loan, person.Id, person.Public, requester);
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string domain)
    {
        var school = await TestApp.AddSchoolAsync(domain, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        return school;
    }

    private static async Task<(int Id, Guid Public)> AddPersonAsync(int schoolId, string name, string phone)
    {
        var id = await PersonAccountFixtures.AddPersonAsync(schoolId, name, phone);
        return (id, await StaffRecordLookup.PublicIdAsync(schoolId, id));
    }

    private static async Task RunAsApproverAsync(int schoolId, string email)
    {
        await TestApp.RunAsUserAsync(schoolId, email, Password, [Roles.Administrator]);
        TestApp.UseTenant(schoolId);
    }

    private static async Task<Guid> RequestAsync(Guid staff, Guid campus) =>
        await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand
        {
            StaffId = staff,
            CampusId = campus,
            Principal = 200m,
            InstallmentCount = 2,
            StartRecoveryMonth = new DateOnly(2027, 2, 1),
            Reason = "Advance.",
        });

    private static async Task<IReadOnlyList<EmployeeLoanDto>> LoansAsync(Guid campus) =>
        await TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetEmployeeLoansQuery { CampusId = campus });

    private sealed record Loan(int SchoolId, Guid Campus, Guid LoanId, int PersonId, Guid PersonPublicId, string RequesterId);
}
