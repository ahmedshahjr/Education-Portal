using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Application.StaffProfiles.Commands.DecideIbanChange;
using EducationPortal.Application.StaffProfiles.Queries.GetIbanChanges;
using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Users;
using EducationPortal.Application.HrPayroll.Commands.ApplyLeave;
using EducationPortal.Application.HrPayroll.Commands.ApprovePayrollRun;
using EducationPortal.Application.HrPayroll.Commands.DecideLeave;
using EducationPortal.Application.HrPayroll.Commands.DecideEmployeeLoan;
using EducationPortal.Application.HrPayroll.Commands.DisbursePayrollRun;
using EducationPortal.Application.HrPayroll.Commands.PostPayrollPostings;
using EducationPortal.Application.HrPayroll.Commands.PreparePayrollRun;
using EducationPortal.Application.HrPayroll.Commands.RecalculatePayrollRun;
using EducationPortal.Application.HrPayroll.Commands.SetLeaveAllowance;
using EducationPortal.Application.HrPayroll.Commands.RequestEmployeeLoan;
using EducationPortal.Application.HrPayroll.Commands.SettleEmployeeLoan;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetEmployeeLoans;
using EducationPortal.Application.HrPayroll.Queries.GetPayrollRun;
using EducationPortal.Application.HrPayroll.Queries.ExportPayrollBankFile;
using EducationPortal.Application.HrPayroll.Queries.GetPayrollRuns;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.HrPayroll.Queries.GetPayslip;
using EducationPortal.Application.StaffProfiles.Commands.SetStaffAllowance;
using EducationPortal.Application.TeacherPortal.Queries.GetMyPayslipPdf;
using EducationPortal.Application.TeacherPortal.Queries.GetMyPayslips;
using EducationPortal.Application.StaffProfiles.Commands.DecideSalaryChange;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.StaffProfiles.Commands.RequestSalaryChange;
using EducationPortal.Application.StaffProfiles.Commands.SetStaffSecureDetails;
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
/// The monthly payroll run (EDP-59): a preparer drafts it from the paid staff less the loan instalments due, a second person
/// approves it, and approval recovers the instalments. Covers the totals, the preparer's refusal, one run per month, the closed
/// period, a negative net pay, and the denial cases: another school, a campus the user is not assigned to, a user without the
/// Create right, and the HR and payroll module switched off.
/// </summary>
public class PayrollRunTests : TestBase
{
    private static readonly DateOnly Dob = new(1990, 5, 1);
    private static readonly DateOnly Joining = new(2026, 8, 1);
    private static readonly DateOnly RunMonth = new(2027, 2, 15);
    private static readonly DateOnly FebruaryFirst = new(2027, 2, 1);

    [Test]
    public async Task ShouldPrepareApproveAndRecoverTheDueLoanInstalment()
    {
        var school = await SetUpSchoolAsync("Payroll Happy", "payroll-happy.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        var loan = await RequestLoanAsync(school, campus, hina, principal: 300m, installments: 3);
        await ApproveLoanAsync(school, loan);

        var run = await PrepareAsync(campus, RunMonth);

        var draft = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });
        draft.Status.ShouldBe(PayrollRunStatus.Draft);
        draft.BillingMonth.ShouldBe(FebruaryFirst);
        draft.Lines.Count.ShouldBe(2);
        draft.Lines.Single(l => l.StaffName == "Hina Staff").ShouldSatisfyAllConditions(
            l => l.Basic.ShouldBe(1000m),
            l => l.LoanDeductions.ShouldBe(100m),
            l => l.NetPay.ShouldBe(900m));
        draft.TotalGross.ShouldBe(1500m);
        draft.TotalDeductions.ShouldBe(100m);
        draft.TotalNet.ShouldBe(1400m);
        draft.CanApprove.ShouldBeFalse("the preparer cannot approve the run");

        // The loan is still open until a second person approves the run.
        var loanBefore = (await LoansAsync(campus)).ShouldHaveSingleItem();
        loanBefore.Installments.Single(i => i.Number == 1).IsRecovered.ShouldBeFalse();
        loanBefore.Installments.Single(i => i.Number == 1).PayrollMonth.ShouldBe(FebruaryFirst);

        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        var approved = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });
        approved.Status.ShouldBe(PayrollRunStatus.Approved);
        approved.ApprovedAt.ShouldNotBeNull();
        var loanAfter = (await LoansAsync(campus)).ShouldHaveSingleItem();
        loanAfter.Installments.Single(i => i.Number == 1).IsRecovered.ShouldBeTrue();
        loanAfter.Installments.Single(i => i.Number == 1).PayrollMonth.ShouldBe(FebruaryFirst);
        loanAfter.Installments.Single(i => i.Number == 2).PayrollMonth.ShouldBeNull();
        loanAfter.RemainingBalance.ShouldBe(200m);

        // An approved run is final: it cannot be approved again.
        AsApprover(school);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run }));
        AsAdmin(school);
    }

    [Test]
    public async Task ShouldRefuseAnApprovalByThePersonWhoPreparedTheRun()
    {
        var school = await SetUpSchoolAsync("Payroll Self", "payroll-self.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Zara", 800m);
        var run = await PrepareAsync(campus, RunMonth);

        // Even an administrator with every right cannot approve the run they prepared.
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run }));
        (await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run })).Status.ShouldBe(PayrollRunStatus.Draft);
    }

    [Test]
    public async Task ShouldRefuseASecondRunForTheSameCampusAndMonth()
    {
        var school = await SetUpSchoolAsync("Payroll Twice", "payroll-twice.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Noor", 700m);
        await PrepareAsync(campus, RunMonth);

        await Should.ThrowAsync<ValidationException>(() => PrepareCommandAsync(campus, new DateOnly(2027, 2, 28)));
        (await RunsAsync(campus)).Count.ShouldBe(1);
    }

    [Test]
    public async Task ShouldRefuseAPayrollWithNoStaffWhoHaveASalary()
    {
        var school = await SetUpSchoolAsync("Payroll Empty", "payroll-empty.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);

        await Should.ThrowAsync<ValidationException>(() => PrepareCommandAsync(campus, RunMonth));
    }

    [Test]
    public async Task ShouldRefuseALoanDeductionThatWouldMakeTheNetPayNegative()
    {
        var school = await SetUpSchoolAsync("Payroll Negative", "payroll-negative.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var rashid = await PaidStaffAsync(school, campus, "Rashid", 500m);
        var loan = await RequestLoanAsync(school, campus, rashid, principal: 1000m, installments: 1);
        await ApproveLoanAsync(school, loan);

        await Should.ThrowAsync<ValidationException>(() => PrepareCommandAsync(campus, RunMonth));
        (await RunsAsync(campus)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldDeductApprovedUnpaidLeaveOfTheMonthAtBasicPerCalendarDay()
    {
        var school = await SetUpSchoolAsync("Payroll Unpaid", "payroll-unpaid.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        await ApproveLoanAsync(school, await RequestLoanAsync(school, campus, hina, principal: 300m, installments: 3));

        // Unpaid leave from 30 January to 2 February: only 1 and 2 February fall in the billing month, both working days (Monday and Tuesday).
        var leave = await ApplyLeaveAsync(school, campus, hina, LeaveType.Unpaid, new DateOnly(2027, 1, 30), new DateOnly(2027, 2, 2));
        await ApproveLeaveAsync(school, leave);

        var run = await PrepareAsync(campus, RunMonth);

        // February 2027 has 20 working days (28 days less 8 weekend days): 1000 x 2 / 20 = 100.00 of unpaid leave; the loan adds 100.00.
        var draft = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });
        draft.Lines.Single(l => l.StaffName == "Hina Staff").ShouldSatisfyAllConditions(
            l => l.Basic.ShouldBe(1000m),
            l => l.Allowances.ShouldBe(0m, "no allowance is set for this staff member"),
            l => l.UnpaidLeave.ShouldBe(100m),
            l => l.LoanDeductions.ShouldBe(100m),
            l => l.NetPay.ShouldBe(800m));
        draft.TotalDeductions.ShouldBe(200m);
        draft.TotalNet.ShouldBe(1300m);

        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        var payslip = await TestApp.SendAsync<PayslipDto>(new GetPayslipQuery { RunId = run, StaffId = hina });
        payslip.ShouldSatisfyAllConditions(
            p => p.UnpaidLeave.ShouldBe(100m),
            p => p.NetPay.ShouldBe(800m));
    }

    [Test]
    public async Task ShouldNotDeductLeaveThatIsNotApprovedUnpaidOrInTheMonth()
    {
        var school = await SetUpSchoolAsync("Payroll Leave Ignored", "payroll-leave-ignored.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);

        // Unpaid but in January, unpaid and in February but still pending, and approved but not unpaid.
        var january = await ApplyLeaveAsync(school, campus, hina, LeaveType.Unpaid, new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 12));
        await ApproveLeaveAsync(school, january);
        await ApplyLeaveAsync(school, campus, hina, LeaveType.Unpaid, new DateOnly(2027, 2, 22), new DateOnly(2027, 2, 23));
        var sick = await ApplyLeaveAsync(school, campus, hina, LeaveType.Sick, new DateOnly(2027, 2, 5), new DateOnly(2027, 2, 6));
        await ApproveLeaveAsync(school, sick);

        var run = await PrepareAsync(campus, RunMonth);

        var line = (await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run })).Lines.Single();
        line.UnpaidLeave.ShouldBe(0m);
        line.NetPay.ShouldBe(1000m);
    }

    [Test]
    public async Task ShouldRefuseARunWhereLoanAndUnpaidLeaveTogetherExceedTheBasicPay()
    {
        var school = await SetUpSchoolAsync("Payroll Leave Negative", "payroll-leave-negative.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var rashid = await PaidStaffAsync(school, campus, "Rashid", 500m);
        await ApproveLoanAsync(school, await RequestLoanAsync(school, campus, rashid, principal: 400m, installments: 1));
        var leave = await ApplyLeaveAsync(school, campus, rashid, LeaveType.Unpaid, FebruaryFirst, new DateOnly(2027, 2, 10));
        await ApproveLeaveAsync(school, leave);

        // 1 to 10 February: 8 working days, so 500 x 8 / 20 = 200.00 of unpaid leave, and 400 of loan: together more than the 500 basic pay.
        await Should.ThrowAsync<ValidationException>(() => PrepareCommandAsync(campus, RunMonth));
        (await RunsAsync(campus)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldNotDoubleCountTheUnpaidLeaveWhenThePreparationIsRepeated()
    {
        var school = await SetUpSchoolAsync("Payroll Leave Repeat", "payroll-leave-repeat.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await ApproveLeaveAsync(school, await ApplyLeaveAsync(school, campus, hina, LeaveType.Unpaid, new DateOnly(2027, 2, 10), new DateOnly(2027, 2, 11)));
        var run = await PrepareAsync(campus, RunMonth);

        // A second preparation for the same month is refused, so the draft keeps one deduction of 100.00 (2 of 20 working days).
        await Should.ThrowAsync<ValidationException>(() => PrepareCommandAsync(campus, RunMonth));

        var draft = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });
        draft.Lines.Single().UnpaidLeave.ShouldBe(100m);
        draft.TotalDeductions.ShouldBe(100m);
        (await RunsAsync(campus)).Count.ShouldBe(1);
    }

    [Test]
    public async Task ShouldRefuseAPreparationInsideAClosedPayrollPeriod()
    {
        var school = await SetUpSchoolAsync("Payroll Lock", "payroll-lock.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Imran", 600m);

        // A cutoff cannot be after today, so the closed period is a past month: the cutoff covers October 2026.
        var closedMonth = new DateOnly(2026, 10, 15);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.HrPayrollRuns, CutoffDate = new DateOnly(2026, 11, 1) });
        await Should.ThrowAsync<DataLockViolationException>(() => PrepareCommandAsync(campus, closedMonth));
        (await RunsAsync(campus)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldNotShowOrPrepareAnotherSchoolsPayrollRun()
    {
        var one = await SetUpSchoolAsync("Payroll Isolation One", "payroll-iso-one.localhost");
        var two = await SetUpSchoolAsync("Payroll Isolation Two", "payroll-iso-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        await PaidStaffAsync(two, campusOfTwo, "Omar", 900m);
        var runOfTwo = await PrepareAsync(campusOfTwo, RunMonth);

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetPayrollRunQuery { RunId = runOfTwo }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = runOfTwo }));
        await Should.ThrowAsync<NotFoundException>(() => PrepareCommandAsync(campusOfTwo, RunMonth));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<PayrollRunSummaryDto>>(new GetPayrollRunsQuery { CampusId = campusOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Payroll Campus", "payroll-campus.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Sana", 650m);
        await TestApp.RunAsUserAsync(school.Id, "clerk@payroll-campus.localhost", TestApp.AdministratorPassword, []);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<PayrollRunSummaryDto>>(new GetPayrollRunsQuery { CampusId = campus }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => PrepareCommandAsync(campus, RunMonth));
    }

    [Test]
    public async Task ShouldRefusePreparingWithoutTheCreateRight()
    {
        var school = await SetUpSchoolAsync("Payroll Rights", "payroll-rights.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Hamza", 550m);

        var viewerId = await TestApp.RunAsUserAsync(school.Id, "viewer@payroll-rights.localhost", TestApp.AdministratorPassword, []);
        await GiveHrPayrollAccessAsync(school.Id, viewerId, canView: true);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => PrepareCommandAsync(campus, RunMonth));
        (await TestApp.SendAsync<IReadOnlyList<PayrollRunSummaryDto>>(new GetPayrollRunsQuery { CampusId = campus })).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldListEachRunWithItsEmployeesTotalsAndBothSigners()
    {
        var school = await SetUpSchoolAsync("Payroll List", "payroll-list.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        var loan = await RequestLoanAsync(school, campus, hina, principal: 300m, installments: 3);
        await ApproveLoanAsync(school, loan);
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        var listed = (await RunsAsync(campus)).ShouldHaveSingleItem();
        listed.Id.ShouldBe(run);
        listed.EmployeeCount.ShouldBe(2);
        listed.TotalGross.ShouldBe(1500m);
        listed.TotalDeductions.ShouldBe(100m);
        listed.TotalNet.ShouldBe(1400m);
        listed.Status.ShouldBe(PayrollRunStatus.Approved);
        listed.PreparedByName.ShouldBeNull();
        listed.ApprovedByName.ShouldBeNull();

        await PersonAccountFixtures.LinkAccountAsync("admin@payroll-list.localhost", await PersonAccountFixtures.AddPersonAsync(school.Id, "Pia", "+923001230301"));
        TestApp.UseTenant(school.Id);
        var named = (await TestApp.SendAsync<IReadOnlyList<PayrollRunSummaryDto>>(new GetPayrollRunsQuery { CampusId = campus })).ShouldHaveSingleItem();
        named.PreparedByName.ShouldBe("Pia Khan");
        listed.ApprovedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldFilterTheRunsByBillingMonthAndStatus()
    {
        var school = await SetUpSchoolAsync("Payroll Filter", "payroll-filter.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Yusuf", 600m);
        var february = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = february });
        AsAdmin(school);
        var march = await PrepareAsync(campus, new DateOnly(2027, 3, 1));

        (await RunsAsync(campus)).Select(r => r.Id).ToArray().ShouldBe([march, february], "newest month first");
        (await RunsAsync(campus, month: new DateOnly(2027, 2, 20))).Select(r => r.Id).ToArray().ShouldBe([february]);
        (await RunsAsync(campus, status: PayrollRunStatus.Draft)).Select(r => r.Id).ToArray().ShouldBe([march]);
        (await RunsAsync(campus, status: PayrollRunStatus.Approved)).Select(r => r.Id).ToArray().ShouldBe([february]);
        (await RunsAsync(campus, month: new DateOnly(2027, 2, 1), status: PayrollRunStatus.Draft)).ShouldBeEmpty();
        (await RunsAsync(campus, month: new DateOnly(2027, 4, 1))).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldNotListAnotherSchoolsRunsWhenFilteredByMonth()
    {
        var one = await SetUpSchoolAsync("Payroll Month One", "payroll-month-one.localhost");
        var two = await SetUpSchoolAsync("Payroll Month Two", "payroll-month-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        await PaidStaffAsync(two, campusOfTwo, "Dania", 700m);
        await PrepareAsync(campusOfTwo, RunMonth);

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => RunsAsync(campusOfTwo, month: FebruaryFirst));
    }

    [Test]
    public async Task ShouldRefuseTheRunListWithoutTheViewRight()
    {
        var school = await SetUpSchoolAsync("Payroll No View", "payroll-no-view.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Ruqayya", 650m);
        var noRightsId = await TestApp.RunAsUserAsync(school.Id, "norights@payroll-no-view.localhost", TestApp.AdministratorPassword, []);
        await GiveHrPayrollAccessAsync(school.Id, noRightsId, canView: false);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => RunsAsync(campus));
        await Should.ThrowAsync<ForbiddenAccessException>(() => RunsAsync(campus, month: RunMonth));
    }

    [Test]
    public async Task ShouldRefuseThePayrollWhenTheHrPayrollModuleIsNotEnabled()
    {
        var school = await TestApp.AddSchoolAsync("Payroll Module", "payroll-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@payroll-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<PayrollRunSummaryDto>>(new GetPayrollRunsQuery { CampusId = campus }));
    }

    [Test]
    public async Task ShouldGiveAStaffMembersPayslipOnlyOnceTheRunIsApproved()
    {
        var school = await SetUpSchoolAsync("Payslip Happy", "payslip-happy.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        var loan = await RequestLoanAsync(school, campus, hina, principal: 300m, installments: 3);
        await ApproveLoanAsync(school, loan);
        var run = await PrepareAsync(campus, RunMonth);

        // A draft can still change, so it has no payslip yet.
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new GetPayslipQuery { RunId = run, StaffId = hina }));

        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        var payslip = await TestApp.SendAsync<PayslipDto>(new GetPayslipQuery { RunId = run, StaffId = hina });
        payslip.ShouldSatisfyAllConditions(
            p => p.StaffName.ShouldBe("Hina Staff"),
            p => p.CampusName.ShouldNotBeEmpty(),
            p => p.BillingMonth.ShouldBe(FebruaryFirst),
            p => p.Basic.ShouldBe(1000m),
            p => p.LoanDeductions.ShouldBe(100m),
            p => p.NetPay.ShouldBe(900m),
            p => p.ApprovedAt.ShouldNotBeNull());

        // Someone who is not paid in this run has no payslip in it.
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetPayslipQuery { RunId = run, StaffId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsPayslip()
    {
        var one = await SetUpSchoolAsync("Payslip Isolation One", "payslip-iso-one.localhost");
        var two = await SetUpSchoolAsync("Payslip Isolation Two", "payslip-iso-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        var omar = await PaidStaffAsync(two, campusOfTwo, "Omar", 900m);
        var runOfTwo = await PrepareAsync(campusOfTwo, RunMonth);
        AsApprover(two);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = runOfTwo });

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetPayslipQuery { RunId = runOfTwo, StaffId = omar }));
    }

    [Test]
    public async Task ShouldRefuseAPayslipForACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Payslip Campus", "payslip-campus.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var sana = await PaidStaffAsync(school, campus, "Sana", 650m);
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        await TestApp.RunAsUserAsync(school.Id, "clerk@payslip-campus.localhost", TestApp.AdministratorPassword, []);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new GetPayslipQuery { RunId = run, StaffId = sana }));
    }

    [Test]
    public async Task ShouldExportTheNetPayAndTheDecryptedAccountOfEachStaffMemberOnceApproved()
    {
        var school = await SetUpSchoolAsync("Bank File Happy", "bank-file-happy.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        var bilal = await PaidStaffAsync(school, campus, "Bilal", 500m);
        await SetIbanAsync(school, hina, "GB82 WEST 1234 5698 7654 32");
        await SetIbanAsync(school, bilal, "DE89 3704 0044 0532 0130 00");
        var run = await PrepareAsync(campus, RunMonth);

        // A draft can still change, so its bank file is refused.
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ExportPayrollBankFileQuery { RunId = run }));

        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        var file = await TestApp.SendAsync<PayrollBankFileDto>(new ExportPayrollBankFileQuery { RunId = run });
        file.BillingMonth.ShouldBe(FebruaryFirst);
        var lines = file.Csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        lines.Length.ShouldBe(3, "one header and one line per staff member");
        lines[0].ShouldBe(PayrollBankCsv.Header);
        lines.ShouldContain(line => line.Contains("Hina Staff,GB82WEST12345698765432,1000.00,2027-02,Payroll 2027-02", StringComparison.Ordinal));
        lines.ShouldContain(line => line.Contains("Bilal Staff,DE89370400440532013000,500.00,2027-02,Payroll 2027-02", StringComparison.Ordinal));
    }

    [Test]
    public async Task ShouldRefuseTheBankFileWhenAStaffMemberHasNoAccount()
    {
        var school = await SetUpSchoolAsync("Bank File Missing", "bank-file-missing.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        await SetIbanAsync(school, hina, "GB82 WEST 1234 5698 7654 32");
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ExportPayrollBankFileQuery { RunId = run }));
    }

    [Test]
    public async Task ShouldNotExportTheBankFileOfAnotherSchool()
    {
        var one = await SetUpSchoolAsync("Bank File Isolation One", "bank-iso-one.localhost");
        var two = await SetUpSchoolAsync("Bank File Isolation Two", "bank-iso-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        var omar = await PaidStaffAsync(two, campusOfTwo, "Omar", 900m);
        await SetIbanAsync(two, omar, "GB82 WEST 1234 5698 7654 32");
        var runOfTwo = await PrepareAsync(campusOfTwo, RunMonth);
        AsApprover(two);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = runOfTwo });

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new ExportPayrollBankFileQuery { RunId = runOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseTheBankFileWithoutTheExportRight()
    {
        var school = await SetUpSchoolAsync("Bank File Rights", "bank-file-rights.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await SetIbanAsync(school, hina, "GB82 WEST 1234 5698 7654 32");
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });

        var viewerId = await TestApp.RunAsUserAsync(school.Id, "viewer@bank-file-rights.localhost", TestApp.AdministratorPassword, []);
        await GiveHrPayrollAccessAsync(school.Id, viewerId, canView: true);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new ExportPayrollBankFileQuery { RunId = run }));
    }

    [Test]
    public async Task ShouldDisburseAnApprovedRunAndKeepItsBankFileAndPayslips()
    {
        var school = await SetUpSchoolAsync("Disburse Happy", "disburse-happy.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await SetIbanAsync(school, hina, "GB82 WEST 1234 5698 7654 32");
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        await TestApp.SendAsync(new DisbursePayrollRunCommand { RunId = run });

        var disbursed = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });
        disbursed.Status.ShouldBe(PayrollRunStatus.Disbursed);
        disbursed.CanApprove.ShouldBeFalse();
        var audit = await AuditEventAsync(SecurityAuditEventType.PayrollRunDisbursed, run);
        audit.Outcome.ShouldBe(SecurityAuditOutcome.Success);

        using (var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope())
        {
            TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var row = await context.PayrollRuns.SingleAsync(r => r.PublicId == run);
            row.DisbursedBy.ShouldBe(school.AdminId);
            row.DisbursedAt.ShouldNotBeNull();
        }

        // A disbursed run keeps its payslip and its bank file, as an approved run does.
        (await TestApp.SendAsync<PayslipDto>(new GetPayslipQuery { RunId = run, StaffId = hina })).NetPay.ShouldBe(1000m);
        (await TestApp.SendAsync<PayrollBankFileDto>(new ExportPayrollBankFileQuery { RunId = run })).Csv.ShouldContain("Hina Staff");
    }

    [Test]
    public async Task ShouldRefuseToDisburseADraftRun()
    {
        var school = await SetUpSchoolAsync("Disburse Draft", "disburse-draft.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Noor", 700m);
        var run = await PrepareAsync(campus, RunMonth);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new DisbursePayrollRunCommand { RunId = run }));
        (await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run })).Status.ShouldBe(PayrollRunStatus.Draft);
    }

    [Test]
    public async Task ShouldRefuseToDisburseARunTwiceAndKeepItImmutable()
    {
        var school = await SetUpSchoolAsync("Disburse Twice", "disburse-twice.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Zara", 800m);
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);
        await TestApp.SendAsync(new DisbursePayrollRunCommand { RunId = run });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new DisbursePayrollRunCommand { RunId = run }));

        // A disbursed run is immutable like an approved one: it cannot be approved again.
        AsApprover(school);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run }));
        AsAdmin(school);
        (await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run })).Status.ShouldBe(PayrollRunStatus.Disbursed);
    }

    [Test]
    public async Task ShouldStopASecondSaveOfARunThatWasDisbursedMeanwhile()
    {
        // Two racing disbursements both read the run as Approved. The row version (xmin) makes the second save fail.
        var school = await SetUpSchoolAsync("Disburse Race", "disburse-race.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Yusuf", 600m);
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });

        using var racing = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(racing.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var racingContext = racing.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stale = await racingContext.PayrollRuns.SingleAsync(r => r.PublicId == run);

        AsAdmin(school);
        await TestApp.SendAsync(new DisbursePayrollRunCommand { RunId = run });

        stale.Disburse(school.AdminId, DateTimeOffset.UtcNow);
        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => racingContext.SaveChangesAsync());

        (await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run })).Status.ShouldBe(PayrollRunStatus.Disbursed);
    }

    [Test]
    public async Task ShouldNotDisburseAnotherSchoolsRun()
    {
        var one = await SetUpSchoolAsync("Disburse Isolation One", "disburse-iso-one.localhost");
        var two = await SetUpSchoolAsync("Disburse Isolation Two", "disburse-iso-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        await PaidStaffAsync(two, campusOfTwo, "Omar", 900m);
        var runOfTwo = await PrepareAsync(campusOfTwo, RunMonth);
        AsApprover(two);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = runOfTwo });

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new DisbursePayrollRunCommand { RunId = runOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseToDisburseWithoutTheExportRight()
    {
        var school = await SetUpSchoolAsync("Disburse Rights", "disburse-rights.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Hamza", 550m);
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });

        var viewerId = await TestApp.RunAsUserAsync(school.Id, "viewer@disburse-rights.localhost", TestApp.AdministratorPassword, []);
        await GiveHrPayrollAccessAsync(school.Id, viewerId, canView: true);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new DisbursePayrollRunCommand { RunId = run }));
        (await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run })).Status.ShouldBe(PayrollRunStatus.Approved);
    }

    [Test]
    public async Task ShouldRefuseToDisburseWhenTheHrPayrollModuleIsNotEnabled()
    {
        var school = await TestApp.AddSchoolAsync("Disburse Module", "disburse-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@disburse-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new DisbursePayrollRunCommand { RunId = Guid.NewGuid() }));
    }

    /// <summary>Sets the bank account of a paid staff member as the administrator, through the encrypted-details command.</summary>
    [Test]
    public async Task ShouldShowEachStaffMemberOnlyTheirOwnPayslipsOfApprovedRuns()
    {
        var school = await SetUpSchoolAsync("Payslip Self", "payslip-self.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        var run = await PrepareAsync(campus, RunMonth);
        var hinaAccount = await CreateAccountForPersonAsync(school.Id, hina, "hina@payslip-self.localhost");

        // A draft run has no payslip yet.
        TestApp.RunAsExistingUser(school.Id, hinaAccount, [Roles.Administrator]);
        (await TestApp.SendAsync<IReadOnlyList<MyPayslipDto>>(new GetMyPayslipsQuery())).ShouldBeEmpty();

        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });

        // Hina sees her own line only: Bilal's pay on the same run never shows.
        TestApp.RunAsExistingUser(school.Id, hinaAccount, [Roles.Administrator]);
        var mine = (await TestApp.SendAsync<IReadOnlyList<MyPayslipDto>>(new GetMyPayslipsQuery())).ShouldHaveSingleItem();
        mine.ShouldSatisfyAllConditions(
            p => p.RunId.ShouldBe(run),
            p => p.Basic.ShouldBe(1000m),
            p => p.NetPay.ShouldBe(1000m));
    }

    [Test]
    public async Task ShouldRefuseMyPayslipsToAnAccountWithNoLinkedPerson()
    {
        var school = await SetUpSchoolAsync("Payslip Admin", "payslip-admin.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Hina", 1000m);
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });

        AsAdmin(school);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<MyPayslipDto>>(new GetMyPayslipsQuery()));
    }

    [Test]
    public async Task ShouldRefuseMyPayslipsWhenTheHrPayrollModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Payslip Module Off", "payslip-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff]);
        var adminId = await TestApp.RunAsUserAsync(school.Id, "admin@payslip-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, adminId, [Roles.Administrator]);

        var refused = await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<MyPayslipDto>>(new GetMyPayslipsQuery()));

        refused.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldGiveMyOwnPayslipPdfOnlyForAnApprovedRunOfMyOwnLine()
    {
        var school = await SetUpSchoolAsync("Payslip Pdf Self", "payslip-pdf-self.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        var run = await PrepareAsync(campus, RunMonth);
        var hinaAccount = await CreateAccountForPersonAsync(school.Id, hina, "hina@payslip-pdf-self.localhost");

        // A draft run has no payslip yet, so the endpoint answers as if the run did not exist.
        TestApp.RunAsExistingUser(school.Id, hinaAccount, [Roles.Administrator]);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetMyPayslipPdfQuery { RunId = run }));

        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });

        // Hina gets her own line: the name and pay are hers, and Bilal's line on the same run is never read.
        TestApp.RunAsExistingUser(school.Id, hinaAccount, [Roles.Administrator]);
        var mine = await TestApp.SendAsync<PayslipDto>(new GetMyPayslipPdfQuery { RunId = run });
        mine.ShouldSatisfyAllConditions(
            p => p.StaffName.ShouldBe("Hina Staff"),
            p => p.NetPay.ShouldBe(1000m));
    }

    [Test]
    public async Task ShouldRefuseMyPayslipPdfToAnAccountWithNoLinkedPersonAndToAnotherSchool()
    {
        var one = await SetUpSchoolAsync("Payslip Pdf Admin", "payslip-pdf-admin.localhost");
        var two = await SetUpSchoolAsync("Payslip Pdf Other", "payslip-pdf-other.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        await PaidStaffAsync(two, campusOfTwo, "Omar", 900m);
        var runOfTwo = await PrepareAsync(campusOfTwo, RunMonth);
        AsApprover(two);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = runOfTwo });

        // The school administrator has no linked person, so the portal is refused.
        AsAdmin(two);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new GetMyPayslipPdfQuery { RunId = runOfTwo }));

        // Another school never sees this run at all, not even a staff member of it.
        var campusOfOne = await MainCampusPublicIdAsync(one.Id);
        var sana = await PaidStaffAsync(one, campusOfOne, "Sana", 800m);
        var sanaAccount = await CreateAccountForPersonAsync(one.Id, sana, "sana@payslip-pdf-admin.localhost");
        TestApp.RunAsExistingUser(one.Id, sanaAccount, [Roles.Administrator]);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetMyPayslipPdfQuery { RunId = runOfTwo }));
    }

    /// <summary>Reads the security audit row of one event type for one target, as the master tenant.</summary>
    private static async Task<SecurityAuditEvent> AuditEventAsync(SecurityAuditEventType eventType, Guid target)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents.SingleAsync(e => e.EventType == eventType && e.TargetId == target.ToString());
    }

    /// <summary>Creates the login account of a person of the school, as staff do, and returns its id.</summary>
    private static async Task<string> CreateAccountForPersonAsync(int schoolId, Guid person, string email)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var internalId = await context.UserDetails.Where(u => u.PublicId == person).Select(u => u.Id).SingleAsync();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var (result, userId) = await identity.CreatePersonAccountAsync(schoolId, internalId, email, TestApp.AdministratorPassword);
        result.Succeeded.ShouldBeTrue();
        return userId;
    }

    private static async Task SetIbanAsync(PayrollSchool school, Guid person, string iban)
    {
        AsAdmin(school);
        var profile = await StaffProfileIdAsync(school.Id, person);
        await TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profile, Iban = iban });
        var change = (await TestApp.SendAsync<IReadOnlyList<IbanChangeDto>>(new GetIbanChangesQuery { StaffId = profile })).First();
        AsApprover(school);
        await TestApp.SendAsync(new DecideIbanChangeCommand { ChangeId = change.Id, Approve = true });
        AsAdmin(school);
    }

    /// <summary>Creates the login account of a staff member, as staff do, with an email, and returns its id.</summary>
    private static async Task<string> CreatePayrollAccountAsync(int schoolId, Guid person, string email)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var internalId = await context.UserDetails.Where(u => u.PublicId == person).Select(u => u.Id).SingleAsync();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var (result, userId) = await identity.CreatePersonAccountAsync(schoolId, internalId, email, TestApp.AdministratorPassword);
        result.Succeeded.ShouldBeTrue();
        return userId;
    }

    private static async Task<Guid> StaffProfileIdAsync(int schoolId, Guid person)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await (
            from profile in context.StaffProfiles
            join staff in context.UserDetails on profile.UserDetailsId equals staff.Id
            where profile.SchoolId == schoolId && staff.PublicId == person
            select profile.PublicId)
            .SingleAsync();
    }

    /// <summary>
    /// Creates a school with the HR and payroll and staff modules, an administrator (the preparer) and a second administrator
    /// (the approver). The administrator is signed in at the end.
    /// </summary>
    private static async Task<PayrollSchool> SetUpSchoolAsync(string name, string domain, bool withLedger = false)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, withLedger ? [ModuleCode.HrPayroll, ModuleCode.Staff, ModuleCode.Accounting] : [ModuleCode.HrPayroll, ModuleCode.Staff]);
        var adminId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var approverId = await TestApp.RunAsUserAsync(school.Id, $"approver@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var payrollSchool = new PayrollSchool(school.Id, adminId, approverId);
        AsAdmin(payrollSchool);
        return payrollSchool;
    }

    private static void AsAdmin(PayrollSchool school) => TestApp.RunAsExistingUser(school.Id, school.AdminId, [Roles.Administrator]);

    private static void AsApprover(PayrollSchool school) => TestApp.RunAsExistingUser(school.Id, school.ApproverId, [Roles.Administrator]);

    /// <summary>
    /// Creates a teacher with a salary. The salary change is requested by the administrator and approved by the second
    /// administrator (dual control), so the payroll preparer is never the decider.
    /// </summary>
    [Test]
    public async Task ShouldCountUnpaidLeaveInWorkingDaysAndSkipSchoolHolidays()
    {
        var school = await SetUpSchoolAsync("Payroll Working Days", "payroll-working-days.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await AddHolidayAsync(school.Id, campus, new DateOnly(2027, 2, 9), new DateOnly(2027, 2, 9));

        // 1 to 12 February: ten working days, less the weekend (6 and 7) and the school holiday on 9 February.
        await ApproveLeaveAsync(school, await ApplyLeaveAsync(school, campus, hina, LeaveType.Unpaid, FebruaryFirst, new DateOnly(2027, 2, 12)));

        var run = await PrepareAsync(campus, RunMonth);

        // February has 20 working days less the holiday, 19: 1000 x 9 / 19 = 473.68 of unpaid leave.
        var line = (await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run })).Lines.Single();
        line.UnpaidLeave.ShouldBe(473.68m);
        line.NetPay.ShouldBe(526.32m);
    }

    [Test]
    public async Task ShouldDeductTheActiveStatutoryRatesOfTheSchoolsCountryPack()
    {
        var school = await SetUpSchoolAsync("Payroll Statutory", "payroll-statutory.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Hina", 1000m);
        await BindCountryPackAsync(school.Id, "PAYROLL-TEST", [("EMPLOYEE_PENSION", 5m, true), ("OLD_LEVY", 10m, false)]);

        var run = await PrepareAsync(campus, RunMonth);

        // 5 per cent of 1000 is 50. The deactivated rate is not deducted.
        var draft = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });
        draft.Lines.Single(l => l.StaffName == "Hina Staff").StatutoryDeductions.ShouldBe(50m);
        draft.Lines.Single(l => l.StaffName == "Hina Staff").NetPay.ShouldBe(950m);
        draft.TotalDeductions.ShouldBe(50m);
        draft.TotalNet.ShouldBe(950m);
    }

    [Test]
    public async Task ShouldDeductNothingStatutoryWhenTheCountryPackHasNoRate()
    {
        var school = await SetUpSchoolAsync("Payroll No Rate", "payroll-no-rate.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Hina", 1000m);
        await BindCountryPackAsync(school.Id, "NO-RATES", []);

        var run = await PrepareAsync(campus, RunMonth);

        // Nothing is invented: a pack without a configured rate deducts nothing.
        (await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run })).TotalDeductions.ShouldBe(0m);
    }

    /// <summary>Adds a school holiday for the campus that applies to the staff.</summary>
    private static async Task AddHolidayAsync(int schoolId, Guid campusPublicId, DateOnly start, DateOnly end)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campusId = await context.Campuses.Where(c => c.SchoolId == schoolId && c.PublicId == campusPublicId).Select(c => c.Id).SingleAsync();
        context.Holidays.Add(Holiday.Create(schoolId, campusId, "Staff training", start, end, HolidayType.School, HolidayAudience.Staff, isTentative: false));
        await context.SaveChangesAsync();
    }

    /// <summary>Binds the school to a country pack and gives that pack the statutory rates (code, percent, active).</summary>
    private static async Task BindCountryPackAsync(int schoolId, string packCode, (string Code, decimal Percent, bool Active)[] rates)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var school = await context.Schools.SingleAsync(s => s.Id == schoolId);
        school.BindCountryPack(packCode, 1);
        foreach (var rate in rates)
        {
            var created = CountryPackStatutoryRate.Create(packCode, rate.Code, "Test rate", rate.Percent);
            if (!rate.Active)
            {
                created.Deactivate();
            }

            context.CountryPackStatutoryRates.Add(created);
        }

        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldDeductOnlyTheFebruaryPartOfAPaidLeaveBeyondTheBalanceThatCrossesAMonth()
    {
        var school = await SetUpSchoolAsync("Payroll Tail", "payroll-tail.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        AsAdmin(school);
        await TestApp.SendAsync(new SetLeaveAllowanceCommand { StaffId = hina, CampusId = campus, Type = LeaveType.Annual, Year = 2027, Days = 2 });

        // 25 January to 2 February 2027: 7 working days and 2 weekend days in between, 9 billable days. The allowance covers the
        // first 2 billable days, so the unpaid tail starts on 27 January. February has 2 working days of it (1 and 2 February).
        var leave = await ApplyLeaveAsync(school, campus, hina, LeaveType.Annual, new DateOnly(2027, 1, 25), new DateOnly(2027, 2, 2));
        await ApproveLeaveAsync(school, leave);

        var run = await PrepareAsync(campus, RunMonth);

        // 2 of 20 working days in February at a basic of 1000: 100.00. The January days are not in this billing month.
        var draft = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });
        draft.Lines.Single(l => l.StaffName == "Hina Staff").UnpaidLeave.ShouldBe(100m);
    }

    [Test]
    public async Task ShouldSettleALoanOnceItsLastInstalmentIsRecoveredAndAllowANewOne()
    {
        var school = await SetUpSchoolAsync("Payroll Settled", "payroll-settled.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await ApproveLoanAsync(school, await RequestLoanAsync(school, campus, hina, principal: 300m, installments: 1));
        var run = await PrepareAsync(campus, RunMonth);

        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        var settled = (await LoansAsync(campus)).ShouldHaveSingleItem();
        settled.Status.ShouldBe(EmployeeLoanStatus.Settled);
        settled.RemainingBalance.ShouldBe(0m);
        await RequestLoanAsync(school, campus, hina, principal: 100m, installments: 1);
        (await LoansAsync(campus)).Count.ShouldBe(2);
    }

    [Test]
    public async Task ShouldRefuseToSettleALoanADraftRunDeductsAndNeverDeductASettledLoan()
    {
        var school = await SetUpSchoolAsync("Payroll Loan Exit", "payroll-loan-exit.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        var loan = await RequestLoanAsync(school, campus, hina, principal: 300m, installments: 3);
        await ApproveLoanAsync(school, loan);
        var run = await PrepareAsync(campus, RunMonth);
        var settle = new SettleEmployeeLoanCommand { LoanId = loan, Type = EmployeeLoanAdjustmentType.EarlySettlement, SettledOn = new DateOnly(2026, 1, 1), Note = "Receipt 7" };

        AsApprover(school);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(settle));

        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        await TestApp.SendAsync(settle);

        AsAdmin(school);
        var next = await PrepareAsync(campus, RunMonth.AddMonths(1));
        var draft = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = next });
        draft.Lines.Single(l => l.StaffName == "Hina Staff").LoanDeductions.ShouldBe(0m);
        var settled = (await LoansAsync(campus)).ShouldHaveSingleItem();
        settled.Status.ShouldBe(EmployeeLoanStatus.Settled);
        settled.Adjustment!.Amount.ShouldBe(200m);
    }

    [Test]
    public async Task ShouldCloseThePayrollPeriodWhenARunIsApproved()
    {
        var school = await SetUpSchoolAsync("Payroll Close", "payroll-close.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Hina", 1000m);
        var september = await PrepareAsync(campus, new DateOnly(2026, 9, 1));
        var october = await PrepareAsync(campus, new DateOnly(2026, 10, 1));

        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = october });
        AsAdmin(school);

        (await HrPayrollCutoffAsync(school.Id)).ShouldBe(new DateOnly(2026, 10, 31));
        await Should.ThrowAsync<DataLockViolationException>(() => PrepareCommandAsync(campus, new DateOnly(2026, 8, 1)));
        AsApprover(school);
        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = september }));
        AsAdmin(school);

        // The next month is still open.
        await PrepareAsync(campus, new DateOnly(2026, 11, 1));
    }

    [Test]
    public async Task ShouldOnlyMoveThePayrollCutoffForwardAndNeverIntoTheFuture()
    {
        var school = await SetUpSchoolAsync("Payroll Close Order", "payroll-close-order.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Hina", 1000m);
        var september = await PrepareAsync(campus, new DateOnly(2026, 9, 1));
        var october = await PrepareAsync(campus, new DateOnly(2026, 10, 1));
        var future = await PrepareAsync(campus, RunMonth);

        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = future });
        (await HrPayrollCutoffAsync(school.Id)).ShouldBeNull("a month that has not started closes nothing");

        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = september });
        (await HrPayrollCutoffAsync(school.Id)).ShouldBe(new DateOnly(2026, 9, 30));
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = october });
        (await HrPayrollCutoffAsync(school.Id)).ShouldBe(new DateOnly(2026, 10, 31));
    }

    private static async Task<DateOnly?> HrPayrollCutoffAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.PeriodLocks
            .Where(l => l.SchoolId == schoolId && l.Section == DataLockSection.HrPayrollRuns)
            .Select(l => l.CutoffDate)
            .SingleOrDefaultAsync();
    }

    [Test]
    public async Task ShouldRecalculateADraftRunAndMakeTheCallerItsPreparer()
    {
        var school = await SetUpSchoolAsync("Payroll Recalculate", "payroll-recalculate.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        var loan = await RequestLoanAsync(school, campus, hina, principal: 300m, installments: 3);
        await ApproveLoanAsync(school, loan);
        var run = await PrepareAsync(campus, RunMonth);

        // After the draft: another salaried person joins and an unpaid leave is approved.
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        await ApproveLeaveAsync(school, await ApplyLeaveAsync(school, campus, hina, LeaveType.Unpaid, new DateOnly(2027, 2, 10), new DateOnly(2027, 2, 11)));

        AsApprover(school);
        await TestApp.SendAsync(new RecalculatePayrollRunCommand { RunId = run });
        await TestApp.SendAsync(new RecalculatePayrollRunCommand { RunId = run });

        var draft = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });
        draft.Lines.Count.ShouldBe(2);
        draft.Lines.Single(l => l.StaffName == "Hina Staff").ShouldSatisfyAllConditions(
            l => l.LoanDeductions.ShouldBe(100m),
            l => l.UnpaidLeave.ShouldBe(100m),
            l => l.NetPay.ShouldBe(800m));
        draft.CanApprove.ShouldBeFalse("the person who recalculated cannot approve");
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run }));

        AsAdmin(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        (await LoansAsync(campus)).ShouldHaveSingleItem().RemainingBalance.ShouldBe(200m);

        // An approved run is final.
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RecalculatePayrollRunCommand { RunId = run }));
    }

    [Test]
    public async Task ShouldKeepTheDraftWhenTheRecalculationIsRefused()
    {
        var school = await SetUpSchoolAsync("Payroll Recalc Refused", "payroll-recalc-refused.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 100m);
        var run = await PrepareAsync(campus, RunMonth);
        await ApproveLoanAsync(school, await RequestLoanAsync(school, campus, hina, principal: 500m, installments: 1));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RecalculatePayrollRunCommand { RunId = run }));

        var draft = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });
        draft.TotalNet.ShouldBe(100m);
        draft.TotalDeductions.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldRefuseARecalculationWithoutAccessOrWithTheModuleOff()
    {
        var one = await SetUpSchoolAsync("Payroll Recalc One", "payroll-recalc-one.localhost");
        var two = await SetUpSchoolAsync("Payroll Recalc Two", "payroll-recalc-two.localhost");
        var campus = await MainCampusPublicIdAsync(two.Id);
        await PaidStaffAsync(two, campus, "Omar", 900m);
        var run = await PrepareAsync(campus, RunMonth);
        var command = new RecalculatePayrollRunCommand { RunId = run };

        AsAdmin(one);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(command));

        // A user of the school who is not assigned to the campus, then one with the View right only.
        await TestApp.RunAsUserAsync(two.Id, "clerk@payroll-recalc-two.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(command));
        var viewerId = await TestApp.RunAsUserAsync(two.Id, "viewer@payroll-recalc-two.localhost", TestApp.AdministratorPassword, []);
        await GiveHrPayrollAccessAsync(two.Id, viewerId, canView: true);
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(command));

        var unsubscribed = await TestApp.AddSchoolAsync("Payroll Recalc Off", "payroll-recalc-off.localhost");
        await TestApp.SubscribeAsync(unsubscribed.Id, [ModuleCode.Staff]);
        await TestApp.RunAsUserAsync(unsubscribed.Id, "admin@payroll-recalc-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(command));
    }

    private static async Task<Guid> PaidStaffAsync(PayrollSchool school, Guid campus, string firstName, decimal salary)
    {
        AsAdmin(school);
        var person = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = "Staff", UserType = UserType.Teacher });
        var staffId = await TestApp.SendAsync<Guid>(TeachingCommand(person, campus));
        var change = await TestApp.SendAsync<Guid>(new RequestSalaryChangeCommand { StaffId = staffId, Amount = salary });
        AsApprover(school);
        await TestApp.SendAsync(new DecideSalaryChangeCommand { ChangeId = change, Approve = true });
        AsAdmin(school);
        return person;
    }

    private static async Task<Guid> RequestLoanAsync(PayrollSchool school, Guid campus, Guid staff, decimal principal, int installments)
    {
        AsAdmin(school);
        return await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand
        {
            StaffId = staff,
            CampusId = campus,
            Principal = principal,
            InstallmentCount = installments,
            StartRecoveryMonth = RunMonth,
            Reason = "Advance for payroll test.",
        });
    }

    /// <summary>The second administrator approves the loan, so its instalments exist before the payroll is prepared.</summary>
    private static async Task ApproveLoanAsync(PayrollSchool school, Guid loan)
    {
        AsApprover(school);
        await TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = true });
        AsAdmin(school);
    }

    private sealed record PayrollSchool(int Id, string AdminId, string ApproverId);

    /// <summary>The administrator records a leave for a paid staff member. Its billable days are counted by the use case.</summary>
    private static async Task<Guid> ApplyLeaveAsync(PayrollSchool school, Guid campus, Guid staff, LeaveType type, DateOnly start, DateOnly end)
    {
        AsAdmin(school);
        return await TestApp.SendAsync<Guid>(new ApplyLeaveCommand
        {
            StaffId = staff,
            CampusId = campus,
            Type = type,
            StartDate = start,
            EndDate = end,
            Reason = "Leave for payroll test.",
        });
    }

    /// <summary>The Principal (second administrator) approves a leave, so it counts on the payroll.</summary>
    private static async Task ApproveLeaveAsync(PayrollSchool school, Guid leave)
    {
        AsApprover(school);
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });
        AsAdmin(school);
    }

    private static async Task<Guid> PrepareAsync(Guid campus, DateOnly month) => await PrepareCommandAsync(campus, month);

    private static async Task<Guid> PrepareCommandAsync(Guid campus, DateOnly month) =>
        await TestApp.SendAsync<Guid>(new PreparePayrollRunCommand { CampusId = campus, BillingMonth = month });

    private static async Task<IReadOnlyList<PayrollRunSummaryDto>> RunsAsync(Guid campus, DateOnly? month = null, PayrollRunStatus? status = null) =>
        await TestApp.SendAsync<IReadOnlyList<PayrollRunSummaryDto>>(new GetPayrollRunsQuery { CampusId = campus, Month = month, Status = status });

    private static async Task<IReadOnlyList<EmployeeLoanDto>> LoansAsync(Guid campus) =>
        await TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetEmployeeLoansQuery { CampusId = campus });

    private static OnboardStaffCommand TeachingCommand(Guid person, Guid campusId) => new()
    {
        UserDetailsId = person,
        CampusId = campusId,
        Track = StaffTrack.Teaching,
        ContractType = StaffContractType.Permanent,
        DateOfBirth = Dob,
        JoiningDate = Joining,
        HighestQualification = "BSc",
        MaxWeeklyPeriods = 20,
        SubstituteEligible = false,
    };

    /// <summary>
    /// Gives a user a role on HR and payroll across every campus, and assigns the user to the main campus. With <paramref name="canView"/>
    /// the role has the View right and no Create or Approve right; without it the role holds no right at all.
    /// </summary>
    private static async Task GiveHrPayrollAccessAsync(int schoolId, string userId, bool canView)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, canView ? "Payroll viewer" : "Payroll without rights");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.HrPayroll);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        if (canView)
        {
            context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: false, canExport: false, canViewHistory: false));
        }

        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        // The viewer is also a person assigned to the main campus, so only the missing Create right can refuse the run.
        var person = UserDetails.Create(schoolId, "Payroll", null, "Viewer", UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }

    [Test]
    public async Task ShouldPostAnApprovedRunOnceAsABalancedLedgerEntry()
    {
        var school = await SetUpSchoolAsync("Payroll Ledger", "payroll-ledger.localhost", withLedger: true);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        await ApproveLoanAsync(school, await RequestLoanAsync(school, campus, hina, principal: 300m, installments: 3));
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        var first = await TestApp.SendAsync<PostPayrollPostingsResult>(new PostPayrollPostingsCommand { Now = LedgerNow });
        var second = await TestApp.SendAsync<PostPayrollPostingsResult>(new PostPayrollPostingsCommand { Now = LedgerNow });

        first.ShouldBe(new PostPayrollPostingsResult(1, 0));
        second.ShouldBe(new PostPayrollPostingsResult(0, 0));
        var postings = await ReadPayrollPostingsAsync(school.Id);
        postings.Single().Status.ShouldBe(PayrollPostingStatus.Posted);
        postings.Single().JournalEntryId.ShouldNotBeNull();
        var entries = await ReadPayrollEntriesAsync(school.Id);
        entries.Count.ShouldBe(1);
        entries.Single().Lines.Count.ShouldBe(3);
        entries.Single().Lines.Sum(l => l.Debit).ShouldBe(1500m);
        entries.Single().Lines.Sum(l => l.Credit).ShouldBe(1500m);
    }

    [Test]
    public async Task ShouldPayTheMonthlyAllowanceOnTopOfBasicPayAndDebitItToTheLedger()
    {
        var school = await SetUpSchoolAsync("Payroll Allowance", "payroll-allowance.localhost", withLedger: true);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        AsAdmin(school);
        await TestApp.SendAsync(new SetStaffAllowanceCommand { Id = await StaffProfileIdAsync(school.Id, hina), Amount = 150m });

        var run = await PrepareAsync(campus, RunMonth);

        var line = (await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run })).Lines.Single();
        line.Allowances.ShouldBe(150m);
        line.NetPay.ShouldBe(1150m);
        (await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run })).TotalGross.ShouldBe(1150m);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());

        await TestApp.SendAsync<PostPayrollPostingsResult>(new PostPayrollPostingsCommand { Now = LedgerNow });

        // Basic 1000 and allowance 150 are debited; net pay 1150 is credited. The ledger stays balanced.
        var entry = (await ReadPayrollEntriesAsync(school.Id)).Single();
        entry.Lines.Sum(l => l.Debit).ShouldBe(1150m);
        entry.Lines.Sum(l => l.Credit).ShouldBe(1150m);
    }

    [Test]
    public async Task ShouldRefuseAnAllowanceChangeWithoutTheEditRight()
    {
        var school = await SetUpSchoolAsync("Allowance Rights", "allowance-rights.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        var profileId = await StaffProfileIdAsync(school.Id, hina);

        var viewerId = await TestApp.RunAsUserAsync(school.Id, "viewer@allowance-rights.localhost", TestApp.AdministratorPassword, []);
        await GiveHrPayrollAccessAsync(school.Id, viewerId, canView: true);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SetStaffAllowanceCommand { Id = profileId, Amount = 50m }));
    }

    [Test]
    public async Task ShouldQueueAPayslipNoticeOnlyForStaffWithAnAccountWhenTheRunIsApproved()
    {
        var school = await SetUpSchoolAsync("Payslip Notice", "payslip-notice.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var hina = await PaidStaffAsync(school, campus, "Hina", 1000m);
        await PaidStaffAsync(school, campus, "Bilal", 500m);
        var account = await CreatePayrollAccountAsync(school.Id, hina, "hina.staff@payslip-notice.localhost");
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);

        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });

        // Hina has an account with an email: one in-app and one email notice. Bilal has no account: no notice.
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notices = await context.OutboxMessages.AsNoTracking()
            .Where(m => m.SourceKey.StartsWith("payslip:"))
            .ToListAsync();
        notices.Count.ShouldBe(2);
        notices.ShouldAllBe(m => m.RecipientAccountId == account);
        notices.Select(m => m.Channel).OrderBy(c => c).ShouldBe([OutboxChannel.Email, OutboxChannel.InApp]);
    }

    [Test]
    public async Task ShouldCreditStatutoryDeductionsToTheirOwnLiabilityAccount()
    {
        var school = await SetUpSchoolAsync("Payroll Statutory Ledger", "payroll-statutory-ledger.localhost", withLedger: true);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await PaidStaffAsync(school, campus, "Hina", 1000m);
        await BindCountryPackAsync(school.Id, "PAYROLL-STAT-LEDGER", [("EMPLOYEE_PENSION", 5m, true)]);
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        await TestApp.SendAsync<PostPayrollPostingsResult>(new PostPayrollPostingsCommand { Now = LedgerNow });

        // Basic 1000 is debited; the 50 statutory deduction is credited to 2120, net 950 to 2110, and no loan line on 1301.
        var entry = (await ReadPayrollEntriesAsync(school.Id)).Single();
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var accountCodes = await context.LedgerAccounts.AsNoTracking()
            .Where(a => a.SchoolId == school.Id)
            .ToDictionaryAsync(a => a.Id, a => a.Code);
        var creditsByCode = entry.Lines.Where(l => l.Credit > 0m).ToDictionary(l => accountCodes[l.LedgerAccountId], l => l.Credit);
        creditsByCode.ShouldBe(new Dictionary<string, decimal> { ["2120"] = 50m, ["2110"] = 950m });
        entry.Lines.Sum(l => l.Debit).ShouldBe(1000m);
        entry.Lines.Sum(l => l.Credit).ShouldBe(1000m);
    }

    [Test]
    public async Task ShouldKeepThePayrollPostingFailedWithItsReasonWhenTheChartIsMissing()
    {
        var school = await SetUpSchoolAsync("Payroll No Chart", "payroll-no-chart.localhost", withLedger: true);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Noor", 700m);
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);

        var result = await TestApp.SendAsync<PostPayrollPostingsResult>(new PostPayrollPostingsCommand { Now = LedgerNow });

        result.ShouldBe(new PostPayrollPostingsResult(0, 1));
        var posting = (await ReadPayrollPostingsAsync(school.Id)).Single();
        posting.Status.ShouldBe(PayrollPostingStatus.Failed);
        posting.Attempts.ShouldBe(1);
        posting.LastError.ShouldNotBeNullOrWhiteSpace();
        posting.JournalEntryId.ShouldBeNull();
    }

    [Test]
    public async Task ShouldReturnTheGlVoucherOfAnApprovedRunThatWasPosted()
    {
        var school = await SetUpSchoolAsync("Payroll Voucher", "payroll-voucher.localhost", withLedger: true);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await PaidStaffAsync(school, campus, "Yusuf", 800m);
        var run = await PrepareAsync(campus, RunMonth);
        AsApprover(school);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = run });
        AsAdmin(school);
        await TestApp.SendAsync<PostPayrollPostingsResult>(new PostPayrollPostingsCommand { Now = LedgerNow });

        var detail = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });

        var entry = (await ReadPayrollEntriesAsync(school.Id)).Single();
        detail.PostingStatus.ShouldBe(PayrollPostingStatus.Posted);
        detail.GlVoucherId.ShouldBe(entry.PublicId);
    }

    [Test]
    public async Task ShouldReturnNoGlVoucherForADraftRun()
    {
        var school = await SetUpSchoolAsync("Payroll Voucher Draft", "payroll-voucher-draft.localhost", withLedger: true);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Layla", 750m);
        var run = await PrepareAsync(campus, RunMonth);

        var detail = await TestApp.SendAsync<PayrollRunDetailDto>(new GetPayrollRunQuery { RunId = run });

        detail.PostingStatus.ShouldBeNull();
        detail.GlVoucherId.ShouldBeNull();
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsGlVoucher()
    {
        var one = await SetUpSchoolAsync("Payroll Voucher Iso One", "payroll-voucher-iso-one.localhost", withLedger: true);
        var two = await SetUpSchoolAsync("Payroll Voucher Iso Two", "payroll-voucher-iso-two.localhost", withLedger: true);
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await PaidStaffAsync(two, campusOfTwo, "Tariq", 900m);
        var runOfTwo = await PrepareAsync(campusOfTwo, RunMonth);
        AsApprover(two);
        await TestApp.SendAsync(new ApprovePayrollRunCommand { RunId = runOfTwo });
        AsAdmin(two);
        await TestApp.SendAsync<PostPayrollPostingsResult>(new PostPayrollPostingsCommand { Now = LedgerNow });

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetPayrollRunQuery { RunId = runOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseTheGlVoucherWithoutTheViewRight()
    {
        var school = await SetUpSchoolAsync("Payroll Voucher Rights", "payroll-voucher-rights.localhost", withLedger: true);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await PaidStaffAsync(school, campus, "Farah", 700m);
        var run = await PrepareAsync(campus, RunMonth);
        await TestApp.RunAsUserAsync(school.Id, "outsider@payroll-voucher-rights.localhost", TestApp.AdministratorPassword, []);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new GetPayrollRunQuery { RunId = run }));
    }

    private static readonly DateTimeOffset LedgerNow = new(2027, 3, 2, 6, 0, 0, TimeSpan.Zero);

    private static async Task<List<PayrollPosting>> ReadPayrollPostingsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.PayrollPostings.AsNoTracking().Where(p => p.SchoolId == schoolId).ToListAsync();
    }

    private static async Task<List<JournalEntry>> ReadPayrollEntriesAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.JournalEntries.AsNoTracking().Include(e => e.Lines).Where(e => e.SchoolId == schoolId && e.Source == JournalSource.Payroll).ToListAsync();
    }
}
