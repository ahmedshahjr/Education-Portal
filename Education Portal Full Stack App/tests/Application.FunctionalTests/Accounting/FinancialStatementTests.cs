using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostJournalVoucher;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetAccountLedger;
using EducationPortal.Application.Accounting.Queries.GetFinancialStatement;
using EducationPortal.Application.Accounting.Queries.GetLedgerAccounts;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Accounting;

/// <summary>
/// Financial statements and account ledgers (EDP-47): the trial balance, profit and loss, balance sheet and account
/// ledger read posted lines for the period, and refuse a period that ends before it starts. Another school sees none of it.
/// </summary>
public class FinancialStatementTests : TestBase
{
    private static readonly DateOnly PeriodFrom = new(2026, 12, 1);
    private static readonly DateOnly PeriodTo = new(2026, 12, 31);

    [Test]
    public async Task ShouldShowATrialBalanceThatBalancesForThePeriodOnly()
    {
        await SetupSchoolWithVouchersAsync("Statements Trial");

        var trial = await Statement(FinancialStatementKind.TrialBalance, PeriodFrom, PeriodTo);

        trial.Balanced.ShouldBe(true);
        trial.TotalDebit.ShouldBe(1500m);
        trial.TotalCredit.ShouldBe(1500m);
        trial.Rows.Single(r => r.Code == "5101").Debit.ShouldBe(500m);
        trial.Rows.Single(r => r.Code == "4101").Credit.ShouldBe(1000m);
        trial.Rows.Single(r => r.Code == "1101").Balance.ShouldBe(500m);
        trial.Rows.Any(r => r.Code == "1102").ShouldBeFalse();
    }

    [Test]
    public async Task ShouldShowProfitAndLossForThePeriod()
    {
        await SetupSchoolWithVouchersAsync("Statements Profit");

        var pnl = await Statement(FinancialStatementKind.ProfitAndLoss, PeriodFrom, PeriodTo);

        pnl.NetProfit.ShouldBe(500m);
        pnl.Balanced.ShouldBeNull();
        pnl.Rows.Where(r => !r.IsGroup).Select(r => r.Code).OrderBy(c => c).ToArray().ShouldBe(["4101", "5101"]);
    }

    [Test]
    public async Task ShouldGroupTheAccountsUnderTheirParentsWithoutCountingThemTwice()
    {
        await SetupSchoolWithVouchersAsync("Statements Tree");

        var trial = await Statement(FinancialStatementKind.TrialBalance, PeriodFrom, PeriodTo);

        var assets = trial.Rows.Single(r => r.Code == "1000");
        assets.IsGroup.ShouldBeTrue();
        assets.Balance.ShouldBe(500m);
        trial.Rows[0].Code.ShouldBe("1000");
        trial.Rows.Where(r => !r.IsGroup).Sum(r => r.Debit).ShouldBe(trial.TotalDebit);
    }

    [Test]
    public async Task ShouldCompareWithTheSameDatesOfTheYearBefore()
    {
        await SetupSchoolWithVouchersAsync("Statements Compare");

        var nextDecember = await Statement(FinancialStatementKind.ProfitAndLoss, PeriodFrom.AddYears(1), PeriodTo.AddYears(1));

        var expense = nextDecember.Rows.Single(r => r.Code == "5101");
        expense.Balance.ShouldBe(0m);
        expense.ComparativeBalance.ShouldBe(500m);
        nextDecember.NetProfit.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldShowABalanceSheetThatBalancesWithTheProfitInEquity()
    {
        await SetupSchoolWithVouchersAsync("Statements Balance");

        var sheet = await Statement(FinancialStatementKind.BalanceSheet, PeriodFrom, PeriodTo);

        sheet.TotalAssets.ShouldBe(300m);
        sheet.TotalLiabilitiesAndEquity.ShouldBe(300m);
        sheet.NetProfit.ShouldBe(300m);
        sheet.Balanced.ShouldBe(true);
    }

    [Test]
    public async Task ShouldGiveAnAccountLedgerWithOpeningAndRunningBalances()
    {
        await SetupSchoolWithVouchersAsync("Statements Ledger");
        var accounts = await AccountsByCodeAsync();

        var ledger = await TestApp.SendAsync<AccountLedgerDto>(new GetAccountLedgerQuery
        {
            AccountId = accounts["1101"],
            From = PeriodFrom,
            To = PeriodTo,
        });

        ledger.OpeningBalance.ShouldBe(-200m);
        ledger.Rows.Count.ShouldBe(2);
        ledger.Rows[0].Credit.ShouldBe(500m);
        ledger.Rows[0].Balance.ShouldBe(-700m);
        ledger.Rows[1].Debit.ShouldBe(1000m);
        ledger.Rows[1].Balance.ShouldBe(300m);
        ledger.ClosingBalance.ShouldBe(300m);
        ledger.Rows.ShouldAllBe(r => r.CampusId != Guid.Empty);
    }

    [Test]
    public async Task ShouldRefuseAStatementWithoutItsDates()
    {
        await SetupSchoolWithVouchersAsync("Statements Dates");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<FinancialStatementDto>(new GetFinancialStatementQuery
        {
            Kind = FinancialStatementKind.BalanceSheet,
        }));
    }

    [Test]
    public async Task ShouldRefuseAPeriodThatEndsBeforeItStarts()
    {
        await SetupSchoolWithVouchersAsync("Statements Period");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<FinancialStatementDto>(new GetFinancialStatementQuery
        {
            Kind = FinancialStatementKind.TrialBalance,
            From = PeriodTo,
            To = PeriodFrom,
        }));
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsVouchers()
    {
        await SetupSchoolWithVouchersAsync("Statements Owner");
        var other = await TestApp.AddSchoolAsync("Statements Other", "statements-other.localhost");
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(other.Id);

        var trial = await Statement(FinancialStatementKind.TrialBalance, PeriodFrom, PeriodTo);

        trial.TotalDebit.ShouldBe(0m);
        trial.Rows.ShouldBeEmpty();
    }

    /// <summary>A school with the module, the standard chart and three vouchers: one in November and two in December.</summary>
    private static async Task SetupSchoolWithVouchersAsync(string name)
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync(name, $"{name.ToLowerInvariant().Replace(' ', '-')}.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();

        await PostAsync(campus, new DateOnly(2026, 11, 15), "Opening expense", [Line(accounts["5101"], debit: 200), Line(accounts["1101"], credit: 200)]);
        await PostAsync(campus, new DateOnly(2026, 12, 10), "Electricity", [Line(accounts["5101"], debit: 500), Line(accounts["1101"], credit: 500)]);
        await PostAsync(campus, new DateOnly(2026, 12, 12), "Fee receipt", [Line(accounts["1101"], debit: 1000), Line(accounts["4101"], credit: 1000)]);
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

    private static async Task<FinancialStatementDto> Statement(FinancialStatementKind kind, DateOnly from, DateOnly to) =>
        await TestApp.SendAsync<FinancialStatementDto>(new GetFinancialStatementQuery { Kind = kind, From = from, To = to });

    private static async Task<Dictionary<string, Guid>> AccountsByCodeAsync()
    {
        var accounts = await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery());
        return accounts.ToDictionary(a => a.Code, a => a.Id);
    }

    private static JournalLineInput Line(Guid account, decimal debit = 0, decimal credit = 0) => new(account, debit, credit);

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }

}
