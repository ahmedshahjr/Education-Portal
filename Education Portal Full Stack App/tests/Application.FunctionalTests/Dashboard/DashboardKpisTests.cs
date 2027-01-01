using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostFeeReceiptPostings;
using EducationPortal.Application.Accounting.Commands.PostJournalVoucher;
using System.Globalization;
using EducationPortal.Application.Accounting.Commands.RecordBankPayout;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Dashboard.Cards;
using EducationPortal.Application.Attendance.Commands.SaveDailyRegister;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Application.FunctionalTests.Attendance;
using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.HrPayroll.Commands.ApplyLeave;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffAttendance;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Academics.Commands.CreateCourse;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Exams.Commands.CreateExamPaper;
using EducationPortal.Application.Exams.Commands.CreateExamTerm;
using EducationPortal.Application.Exams.Commands.SubmitMarkSheet;
using EducationPortal.Application.Fees.Commands.ReverseFeeReceipt;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Dashboard;

/// <summary>
/// The live KPI cards of the school dashboard (EDP-50). The active-students card counts each active student once, only in the
/// campuses the user may view and only for the school asking. The card is left out when the Students module is off for the school.
/// </summary>
public class DashboardKpisTests : TestBase
{
    [Test]
    public async Task ShouldCountActiveStudentsOnceAcrossTheCampusesTheSchoolHasAndLeaveOutAnotherSchool()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard One", "dashboard-one.localhost");
        await TestApp.SubscribeAsync(school.Id, []);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-one.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusPublicIdAsync(school.Id);
        var ali = await TestApp.SendAsync<Guid>(AdmissionFor("Ali"));
        var sara = await TestApp.SendAsync<Guid>(AdmissionFor("Sara"));
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = ali, CampusIds = [campusId] });
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = sara, CampusIds = [campusId] });

        var other = await TestApp.AddSchoolAsync("Dashboard Two", "dashboard-two.localhost");
        await TestApp.SubscribeAsync(other.Id, []);
        await TestApp.RunAsUserAsync(other.Id, "admin@dashboard-two.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(other.Id);
        var otherStudent = await TestApp.SendAsync<Guid>(AdmissionFor("Zain"));
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = otherStudent, CampusIds = [await TestApp.MainCampusPublicIdAsync(other.Id)] });

        TestApp.UseTenant(school.Id);
        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());

        var card = dashboard.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.ActiveStudentsKey);
        card.Value.ShouldBe(2);
        card.ByCampus.ShouldHaveSingleItem().Value.ShouldBe(2);
    }

    [Test]
    public async Task ShouldShowTheStudentsCardWithZeroWhenNoStudentsAreEnrolledYet()
    {
        // Students is a core module, so every school has it without a paid subscription. A school with no students shows zero, not no card.
        var school = await TestApp.AddSchoolAsync("Dashboard Empty", "dashboard-empty.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-empty.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());

        var card = dashboard.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.ActiveStudentsKey);
        card.Value.ShouldBe(0);
        card.ByCampus.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldCountStaffProfilesInTheCampusesTheSchoolHasAndShowTheStaffCardWithZero()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard Staff", "dashboard-staff.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-staff.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusPublicIdAsync(school.Id);
        var dashboardBefore = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());
        var staffBefore = dashboardBefore.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.ActiveStaffKey);
        staffBefore.Value.ShouldBe(0);

        var teacher = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Hina", LastName = "Malik", UserType = UserType.Teacher });
        await TestApp.SendAsync(new OnboardStaffCommand
        {
            UserDetailsId = teacher,
            CampusId = campusId,
            Track = StaffTrack.Teaching,
            ContractType = StaffContractType.Permanent,
            DateOfBirth = new DateOnly(1990, 5, 1),
            JoiningDate = new DateOnly(2024, 8, 1),
            HighestQualification = "MSc Mathematics",
            MaxWeeklyPeriods = 24,
            SubstituteEligible = true,
        });

        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());
        var staff = dashboard.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.ActiveStaffKey);
        staff.Value.ShouldBe(1);
        staff.ByCampus.ShouldHaveSingleItem().Value.ShouldBe(1);
    }

    [Test]
    public async Task ShouldTotalFeesCollectedInTheSchoolCurrencyAndNetTheReversals()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Fees Card", "fees-card.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550801", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));
        var second = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 250m));

        var before = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());
        var feesBefore = before.MoneyCards.Single(c => c.Key == GetDashboardKpisQueryHandler.FeesCollectedKey);
        feesBefore.Module.ShouldBe(ModuleCode.Fees);
        feesBefore.Totals.ShouldHaveSingleItem().CurrencyCode.ShouldBe("AED");
        feesBefore.Totals.Single().Amount.ShouldBe(650m);

        await TestApp.RunAsUserAsync(school.Id, "approver@fees-card.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new ReverseFeeReceiptCommand { ReceiptId = second.ReceiptId, Reason = "Entered against the wrong student" });

        var after = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());
        after.MoneyCards.Single(c => c.Key == GetDashboardKpisQueryHandler.FeesCollectedKey).Totals.Single().Amount.ShouldBe(400m);
    }

    [Test]
    public async Task ShouldCountOnlyReceiptsInTheRequestedPeriod()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Fees Period", "fees-period.localhost");
        await CollectFeePaymentTests.AdmitAsync("Sara", "Malik", "+15555550802", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 300m));

        // Receipts are dated 10 April 2026 in the helper.
        var inPeriod = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery
        {
            FromDate = new DateOnly(2026, 4, 1),
            ToDate = new DateOnly(2026, 4, 30),
        });
        inPeriod.MoneyCards.Single(c => c.Key == GetDashboardKpisQueryHandler.FeesCollectedKey).Totals.Single().Amount.ShouldBe(300m);

        var outOfPeriod = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery
        {
            FromDate = new DateOnly(2026, 5, 1),
            ToDate = new DateOnly(2026, 5, 31),
        });
        outOfPeriod.MoneyCards.Single(c => c.Key == GetDashboardKpisQueryHandler.FeesCollectedKey).Totals.Single().Amount.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldLeaveTheFeesCardOutForAUserWithoutTheFeesViewRight()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Fees Denied", "fees-denied.localhost");
        await CollectFeePaymentTests.AdmitAsync("Noor", "Saad", "+15555550803", "Class 1", campus);
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@fees-denied.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveFeesCreateWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());

        dashboard.MoneyCards.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldShowTheCashPositionFromThePostedLedgerAndTheProfitForThePeriod()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Ledger Cards", "ledger-cards.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await CollectFeePaymentTests.AdmitAsync("Omar", "Javed", "+15555550810", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));
        var receipts = await TestApp.SendAsync<PostFeeReceiptPostingsResult>(new PostFeeReceiptPostingsCommand { Now = DateTimeOffset.UtcNow });
        receipts.Posted.ShouldBe(1);

        // Tuition of 500 earned and 200 spent in April, both posted to the ledger: the cash is 400 + 500 - 200.
        await PostAsync(campus, new DateOnly(2026, 4, 10), "Tuition", [Line(await PublicIdAsync(school.Id, "1101"), debit: 500), Line(await PublicIdAsync(school.Id, "4101"), credit: 500)]);
        await PostAsync(campus, new DateOnly(2026, 4, 12), "Supplies", [Line(await PublicIdAsync(school.Id, "5101"), debit: 200), Line(await PublicIdAsync(school.Id, "1101"), credit: 200)]);

        await TestApp.RunAsUserAsync(school.Id, "accountant@ledger-cards.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var dto = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Accountant, FromDate = new DateOnly(2026, 4, 1), ToDate = new DateOnly(2026, 4, 30) });

        dto.MoneyCards.Single(c => c.Key == GetDashboardKpisQueryHandler.ProfitAndLossKey).Totals.Single().Amount.ShouldBe(300m);

        // The cash position is the balance at the end of the chosen period, or today when no end is given: the receipt is dated
        // today, so it is counted only without an end date.
        var cash = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Accountant });
        cash.MoneyCards.Single(c => c.Key == GetDashboardKpisQueryHandler.CashBankKey).Totals.Single().Amount.ShouldBe(700m);

        var otherMonth = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { FromDate = new DateOnly(2026, 5, 1), ToDate = new DateOnly(2026, 5, 31) });
        otherMonth.MoneyCards.Single(c => c.Key == GetDashboardKpisQueryHandler.ProfitAndLossKey).Totals.Single().Amount.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldLeaveTheCashAndProfitCardsOutForAUserWithoutTheAccountingViewRight()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Ledger Denied", "ledger-denied.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await PostAsync(campus, new DateOnly(2026, 4, 10), "Tuition", [Line(await PublicIdAsync(school.Id, "1101"), debit: 500), Line(await PublicIdAsync(school.Id, "4101"), credit: 500)]);

        await TestApp.RunAsUserAsync(school.Id, "clerk@ledger-denied.localhost", TestApp.AdministratorPassword, []);
        var dto = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Accountant });

        dto.MoneyCards.Select(c => c.Key).ShouldNotContain(GetDashboardKpisQueryHandler.CashBankKey);
        dto.MoneyCards.Select(c => c.Key).ShouldNotContain(GetDashboardKpisQueryHandler.ProfitAndLossKey);
    }

    private static async Task PostAsync(Guid campus, DateOnly date, string narration, IReadOnlyList<JournalLineInput> lines)
    {
        await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = date,
            Narration = narration,
            Lines = lines,
        });
    }

    private static JournalLineInput Line(Guid account, decimal debit = 0, decimal credit = 0) => new(account, debit, credit);

    private static async Task<Guid> PublicIdAsync(int schoolId, string code)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.LedgerAccounts.Where(a => a.SchoolId == schoolId && a.Code == code).Select(a => a.PublicId).SingleAsync();
    }

    [Test]
    public async Task ShouldShowOnlyTheCardsOfTheChosenViewAndNeverWiderThanTheRights()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Dashboard Views", "dashboard-views.localhost");
        await CollectFeePaymentTests.AdmitAsync("Hira", "Anwar", "+15555550804", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 100m));

        var principal = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Principal });
        principal.Cards.Select(c => c.Key).ShouldBe([GetDashboardKpisQueryHandler.ActiveStudentsKey, GetDashboardKpisQueryHandler.ActiveStaffKey, GetDashboardKpisQueryHandler.PendingConcessionsKey]);
        principal.MoneyCards.Select(c => c.Key).ShouldBe([FeeCollectionCards.MonthCollectedKey, FeeCollectionCards.MonthTargetKey]);

        var accountant = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Accountant });
        accountant.Cards.ShouldBeEmpty();
        accountant.MoneyCards.Select(c => c.Key).ShouldBe(
        [
            GetDashboardKpisQueryHandler.FeesCollectedKey,
            FeeAgingCards.CurrentKey, FeeAgingCards.Days1To30Key, FeeAgingCards.Days31To60Key, FeeAgingCards.Days61PlusKey,
            FeeCollectionCards.TodayCounterKey, FeeCollectionCards.TodayOnlineKey,
            GetDashboardKpisQueryHandler.FeesBilledKey, GetDashboardKpisQueryHandler.CashBankKey, GetDashboardKpisQueryHandler.ProfitAndLossKey,
            PayoutDriftCard.Key,
        ]);

        var all = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());
        all.Cards.Count.ShouldBe(7);
        all.MoneyCards.Count.ShouldBe(13);
    }

    [Test]
    public async Task ShouldTotalTheBalanceMoreThan60DaysOverdueInTheAccountantsView()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Defaulters Card", "defaulters-card.localhost");
        await CollectFeePaymentTests.AdmitAsync("Sana", "Iqbal", "+15555550805", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var before = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Accountant });
        var defaultersBefore = before.MoneyCards.Single(c => c.Key == GetDashboardKpisQueryHandler.DefaultersKey);
        defaultersBefore.Module.ShouldBe(ModuleCode.Fees);
        defaultersBefore.Totals.ShouldHaveSingleItem().CurrencyCode.ShouldBe("AED");
        defaultersBefore.Totals.Single().Amount.ShouldBe(1000m);

        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        var after = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Accountant });
        after.MoneyCards.Single(c => c.Key == GetDashboardKpisQueryHandler.DefaultersKey).Totals.Single().Amount.ShouldBe(600m);
    }

    [Test]
    public async Task ShouldSplitTodaysCollectionAndCompareTheMonthWithItsBilling()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Today Cards", "today-cards.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ayesha", "Noor", "+15555550820", "Class 1", campus);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, today.ToString("yyyy-MM", CultureInfo.InvariantCulture));
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 100m) with { ReceivedOn = today });
        await TestApp.SendAsync<CollectFeePaymentResult>(
            CollectFeePaymentTests.Payment(invoice.Id, 150m) with { ReceivedOn = today, Method = PaymentMethod.BankTransfer });

        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());

        decimal Money(string key) => dashboard.MoneyCards.Single(c => c.Key == key).Totals.Single().Amount;
        Money(FeeCollectionCards.TodayCounterKey).ShouldBe(100m);
        Money(FeeCollectionCards.TodayOnlineKey).ShouldBe(150m);
        Money(FeeCollectionCards.MonthCollectedKey).ShouldBe(250m);
        Money(FeeCollectionCards.MonthTargetKey).ShouldBe(1000m);
        var rate = dashboard.Cards.Single(c => c.Key == FeeCollectionRateCard.Key);
        rate.Value.ShouldBe(25);
        rate.ByCampus.ShouldHaveSingleItem().Value.ShouldBe(25);
    }

    [Test]
    public async Task ShouldLeaveTheCollectionRateOutWhenNothingIsBilled()
    {
        await CollectFeePaymentTests.SetUpSchoolAsync("No Bills", "no-bills.localhost");

        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());

        dashboard.Cards.ShouldNotContain(c => c.Key == FeeCollectionRateCard.Key);
    }

    [Test]
    public async Task ShouldShowTheUnreconciledPayoutsAsBookedLessRecorded()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Drift Card", "drift-card.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await TestApp.SendAsync<Guid>(new RecordBankPayoutCommand
        {
            CampusId = campus,
            Reference = "GW-CARD",
            PaidOn = DateOnly.FromDateTime(DateTime.UtcNow),
            Amount = 300m,
        });

        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Accountant });

        dashboard.MoneyCards.Single(c => c.Key == PayoutDriftCard.Key).Totals.Single().Amount.ShouldBe(-300m);
    }

    [Test]
    public async Task ShouldTotalTheFeesBilledInTheSchoolCurrencyInTheAccountantsView()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Fees Billed", "fees-billed.localhost");
        await CollectFeePaymentTests.AdmitAsync("Zara", "Malik", "+15555550806", "Class 1", campus);
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var accountant = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Accountant });
        var card = accountant.MoneyCards.Single(c => c.Key == GetDashboardKpisQueryHandler.FeesBilledKey);
        card.Module.ShouldBe(ModuleCode.Fees);
        card.Totals.ShouldHaveSingleItem().CurrencyCode.ShouldBe("AED");
        card.Totals.Single().Amount.ShouldBe(1000m);
    }

    [Test]
    public async Task ShouldCountTeachingAndNonTeachingStaffSeparatelyInTheHrManagersView()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard Split", "dashboard-split.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-split.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusPublicIdAsync(school.Id);

        var teacher = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Hina", LastName = "Malik", UserType = UserType.Teacher });
        await TestApp.SendAsync(new OnboardStaffCommand
        {
            UserDetailsId = teacher,
            CampusId = campusId,
            Track = StaffTrack.Teaching,
            ContractType = StaffContractType.Permanent,
            DateOfBirth = new DateOnly(1990, 5, 1),
            JoiningDate = new DateOnly(2024, 8, 1),
            HighestQualification = "MSc Mathematics",
            MaxWeeklyPeriods = 24,
            SubstituteEligible = true,
        });
        var clerk = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Omar", LastName = "Ali", UserType = UserType.Staff });
        await TestApp.SendAsync(new OnboardStaffCommand
        {
            UserDetailsId = clerk,
            CampusId = campusId,
            Track = StaffTrack.NonTeaching,
            ContractType = StaffContractType.Permanent,
            DateOfBirth = new DateOnly(1988, 3, 1),
            JoiningDate = new DateOnly(2023, 1, 1),
            Department = NonTeachingDepartment.Admin,
            Designation = "Accounts clerk",
            ShiftRoster = ShiftRoster.Morning,
        });

        var hr = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.HrManager });
        hr.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.ActiveStaffKey).Value.ShouldBe(2);
        hr.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.TeachingStaffKey).Value.ShouldBe(1);
        hr.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.NonTeachingStaffKey).Value.ShouldBe(1);
    }

    [Test]
    public async Task ShouldLoadTheDashboardWithACampusFilterForAnHrManagerWithoutTheStudentsRight()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard Campus HR", "dashboard-campus-hr.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-campus-hr.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campusId = await TestApp.MainCampusPublicIdAsync(school.Id);

        var hrUserId = await TestApp.RunAsUserAsync(school.Id, "hr@dashboard-campus-hr.localhost", TestApp.AdministratorPassword, []);
        await GiveHrViewWithoutStudentsAsync(school.Id, hrUserId);
        TestApp.UseTenant(school.Id);

        // Before the fix this request was refused with 403 because the campus filter demanded the Students right.
        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.HrManager, CampusId = campusId });

        dashboard.Cards.Select(c => c.Key).ShouldContain(GetDashboardKpisQueryHandler.ActiveStaffKey);
        dashboard.Cards.Select(c => c.Key).ShouldNotContain(GetDashboardKpisQueryHandler.ActiveStudentsKey);
    }

    private static async Task GiveHrViewWithoutStudentsAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "HR view only");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        foreach (var code in new[] { ModuleCode.HrPayroll, ModuleCode.Staff })
        {
            var module = await context.Modules.SingleAsync(m => m.Code == code);
            context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, false, false, false, false, false));
        }
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Hira", null, "Manager", UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldShowThePendingLeavesCardOnlyInTheHrManagersViewAndCountOnlyPendingLeaves()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard Hr", "dashboard-hr.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-hr.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        var teacher = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Hina", LastName = "Teacher", UserType = UserType.Teacher });
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Sick, StartDate = today.AddDays(10), EndDate = today.AddDays(10), Reason = "Fever." });
        await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = teacher, CampusId = campus, Type = LeaveType.Annual, StartDate = today.AddDays(20), EndDate = today.AddDays(20), Reason = "Family trip." });

        var hr = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.HrManager });
        hr.Cards.Select(c => c.Key).ShouldBe([
            GetDashboardKpisQueryHandler.ActiveStaffKey,
            GetDashboardKpisQueryHandler.TeachingStaffKey,
            GetDashboardKpisQueryHandler.NonTeachingStaffKey,
            GetDashboardKpisQueryHandler.PendingLeavesKey,
            ClearanceExpiryCard.Key,
        ]);
        hr.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.TeachingStaffKey).Value.ShouldBe(0);
        hr.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.PendingLeavesKey).Value.ShouldBe(2);

        var principal = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Principal });
        // Leaves are part of the principal's approvals queue (EDP-50).
        principal.Cards.Select(c => c.Key).ShouldContain(GetDashboardKpisQueryHandler.PendingLeavesKey);
    }

    [Test]
    public async Task ShouldCountSubmittedMarkSheetsOnTheApprovalsCardOnlyInThePrincipalsView()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard Approvals", "dashboard-approvals.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Exams, ModuleCode.AcademicSetup, ModuleCode.Students, ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-approvals.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        var offering = await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 30,
            SeatsAvailable = 30,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });
        var teacher = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Tara", LastName = "Teacher", UserType = UserType.Teacher });
        var course = await TestApp.SendAsync<Guid>(new CreateCourseCommand { ClassOfferingId = offering, Name = "Math", TeacherId = teacher });
        var scale = GradingScale.Create(school.Id, "Standard", [new GradeBand(0m, 39.99m, "F", 0m), new GradeBand(40m, 100m, "A", 4m)]);
        await TestApp.AddAsync(scale);
        var term = await TestApp.SendAsync<Guid>(new CreateExamTermCommand { CampusId = campus, Name = "Mid Term", AcademicYear = "2026-27", GradingScaleId = scale.PublicId });
        var paper = await TestApp.SendAsync<Guid>(new CreateExamPaperCommand
        {
            ExamTermId = term,
            CourseId = course,
            PaperDate = DateOnly.FromDateTime(DateTime.UtcNow),
            MaximumMarks = 100m,
            PassingMarks = 40m,
            Weight = 20m,
        });
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paper });

        var principal = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Principal });
        principal.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.PendingMarkSheetsKey).Value.ShouldBe(1);

        var hr = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.HrManager });
        hr.Cards.Select(c => c.Key).ShouldNotContain(GetDashboardKpisQueryHandler.PendingMarkSheetsKey);
    }

    [Test]
    public async Task ShouldLeaveThePendingLeavesCardOutWhenTheHrPayrollModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard No Hr", "dashboard-no-hr.localhost");
        await TestApp.SubscribeAsync(school.Id, []);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-no-hr.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var hr = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.HrManager });

        hr.Cards.Select(c => c.Key).ShouldBe([
            GetDashboardKpisQueryHandler.ActiveStaffKey,
            GetDashboardKpisQueryHandler.TeachingStaffKey,
            GetDashboardKpisQueryHandler.NonTeachingStaffKey,
        ]);
    }

    [Test]
    public async Task ShouldCountActiveEnrolmentsInTheAcademicCoordinatorsViewAndShowTodaysAbsencesWithZero()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard Academic", "dashboard-academic.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Attendance]);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-academic.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        var ali = await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550901", "Class 1", campus);
        var sara = await CollectFeePaymentTests.AdmitAsync("Sara", "Khan", "+15555550902", "Class 1", campus);
        var classOffering = await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 30,
            SeatsAvailable = 30,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });
        await TestApp.SendAsync(new EnrolStudentCommand { StudentId = ali, ClassOfferingId = classOffering });
        await TestApp.SendAsync(new EnrolStudentCommand { StudentId = sara, ClassOfferingId = classOffering });

        TestApp.UseTenant(school.Id);
        var academic = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.AcademicCoordinator });
        academic.Cards.Select(c => c.Key).ShouldBe([GetDashboardKpisQueryHandler.ActiveEnrolmentsKey, GetDashboardKpisQueryHandler.TodaysAbsencesKey]);
        academic.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.ActiveEnrolmentsKey).Value.ShouldBe(2);
        academic.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.TodaysAbsencesKey).Value.ShouldBe(0);

        var principal = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Principal });
        principal.Cards.Select(c => c.Key).ShouldNotContain(GetDashboardKpisQueryHandler.ActiveEnrolmentsKey);
    }

    [Test]
    public async Task ShouldShowTodaysAttendanceRateToThePrincipalCountingPresentAndLateMarks()
    {
        var setUp = await AttendanceRegisterTests.SetUpClassAsync("Attendance Rate", "attendance-rate.localhost");
        await AttendanceRegisterTests.SaveMarksAsync(setUp, DateOnly.FromDateTime(DateTime.UtcNow), [
            new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
            new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, "Unwell"),
            new AttendanceMarkInput(setUp.Zain, AttendanceStatus.Late, null),
        ]);

        TestApp.UseTenant(setUp.School.Id);
        var principal = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Principal });

        var card = principal.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.AttendanceRateKey);
        card.Module.ShouldBe(ModuleCode.Attendance);
        card.Value.ShouldBe(67);
        card.ByCampus.Single().Value.ShouldBe(67);
    }

    [Test]
    public async Task ShouldLeaveTheAttendanceRateOutWhenNoRegisterIsMarkedToday()
    {
        var setUp = await AttendanceRegisterTests.SetUpClassAsync("Attendance Empty", "attendance-empty.localhost");
        TestApp.UseTenant(setUp.School.Id);

        var principal = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Principal });

        principal.Cards.Select(c => c.Key).ShouldNotContain(GetDashboardKpisQueryHandler.AttendanceRateKey);
    }

    [Test]
    public async Task ShouldShowTodaysStaffAttendanceRateToTheHrManagerCountingPresentAndLateMarks()
    {
        var school = await TestApp.AddSchoolAsync("Staff Attendance Card", "staff-attendance-card.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@staff-attendance-card.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        TestApp.UseTenant(school.Id);
        var ali = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Ali", LastName = "Staff", UserType = UserType.Teacher });
        var sara = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Sara", LastName = "Staff", UserType = UserType.Teacher });
        var zain = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Zain", LastName = "Staff", UserType = UserType.Teacher });
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = ali, CampusId = campus, Date = today, Status = StaffAttendanceStatus.Present });
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = sara, CampusId = campus, Date = today, Status = StaffAttendanceStatus.Absent });
        await TestApp.SendAsync<Guid>(new RecordStaffAttendanceCommand { StaffId = zain, CampusId = campus, Date = today, Status = StaffAttendanceStatus.Late });

        var hr = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.HrManager });

        var card = hr.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.StaffAttendanceRateKey);
        card.Module.ShouldBe(ModuleCode.HrPayroll);
        card.Value.ShouldBe(67);
    }

    [Test]
    public async Task ShouldLeaveTheStaffAttendanceRateOutWhenNoStaffIsMarkedToday()
    {
        var school = await TestApp.AddSchoolAsync("Staff Attendance Empty", "staff-attendance-empty.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@staff-attendance-empty.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var hr = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.HrManager });

        hr.Cards.Select(c => c.Key).ShouldNotContain(GetDashboardKpisQueryHandler.StaffAttendanceRateKey);
    }

    [Test]
    public async Task ShouldShowNoSchoolWideKpisToAParentOrAStudentEvenWithEveryRight()
    {
        // EDP-115: a parent or a student sees their own children or record, never the school-wide counts or money totals, even
        // when the account holds every right (the administrator role).
        var school = await TestApp.AddSchoolAsync("Dashboard Self Service", "dashboard-self-service.localhost");
        await TestApp.SubscribeAsync(school.Id, []);
        var admin = await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-self-service.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        var studentPublicId = await TestApp.SendAsync<Guid>(AdmissionFor("Ali"));
        var parentPublicId = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Ahmed", LastName = "Khan", UserType = UserType.Parent });
        var parentAccount = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, "dashboard-self-service.localhost", "parent", parentPublicId);
        var studentAccount = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, "dashboard-self-service.localhost", "student", studentPublicId);

        TestApp.RunAsExistingUser(school.Id, parentAccount, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        var asParent = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());
        asParent.Cards.ShouldBeEmpty();
        asParent.MoneyCards.ShouldBeEmpty();

        TestApp.RunAsExistingUser(school.Id, studentAccount, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        var asStudent = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());
        asStudent.Cards.ShouldBeEmpty();
        asStudent.MoneyCards.ShouldBeEmpty();

        TestApp.RunAsExistingUser(school.Id, admin, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        var asAdmin = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());
        asAdmin.Cards.Select(c => c.Key).ShouldContain(GetDashboardKpisQueryHandler.ActiveStudentsKey);
    }

    private static CreateStudentAdmissionCommand AdmissionFor(string firstName) => new()
    {
        FirstName = firstName,
        LastName = "Khan",
        DateOfBirth = new DateOnly(2015, 4, 1),
        Gender = Gender.Female,
        FatherName = "Test Father",
        Nationality = "Pakistani",
        Address = "1 Test Road",
        City = "Lahore",
        ClassApplied = "Class 1",
        GuardianPhone = "+15555550100",
        AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
    };
}
