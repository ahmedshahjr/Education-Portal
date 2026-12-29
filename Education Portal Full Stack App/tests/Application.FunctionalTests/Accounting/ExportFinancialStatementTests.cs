using EducationPortal.Application.Accounting.Commands.CreateLedgerAccount;
using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostJournalVoucher;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.ExportFinancialStatementCsv;
using EducationPortal.Application.Accounting.Queries.GetLedgerAccounts;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Accounting;

/// <summary>
/// The CSV export of a financial statement (EDP-47): the file has the screen's rows and totals, every text cell is quoted, and a
/// formula an account name starts with is neutralised (CSV injection). Export needs the Accounting module and the export right.
/// </summary>
public class ExportFinancialStatementTests : TestBase
{
    private static readonly DateOnly From = new(2026, 12, 1);
    private static readonly DateOnly To = new(2026, 12, 31);

    [Test]
    public async Task ShouldExportTheTrialBalanceWithTheScreensRowsAndTotals()
    {
        var (school, accounts) = await SetUpAsync("Export Rows", "export-rows.localhost");
        await PostAsync(school, new DateOnly(2026, 12, 10), "Electricity", [new JournalLineInput(accounts["5101"], 500m, 0m), new JournalLineInput(accounts["1101"], 0m, 500m)]);

        var csv = await TestApp.SendAsync<string>(new ExportFinancialStatementCsvQuery { Kind = FinancialStatementKind.TrialBalance, From = From, To = To });

        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        lines[0].ShouldBe("\"Code\",\"Name\",\"Type\",\"Tier\",\"Debit\",\"Credit\",\"Balance\",\"Same period last year\"");
        lines.ShouldContain(line => line.StartsWith("\"5101\",") && line.EndsWith(",500.00,0.00,500.00,0.00"));
        lines.ShouldContain(line => line.StartsWith("\"1101\",") && line.EndsWith(",0.00,500.00,-500.00,0.00"));
        lines[^1].ShouldBe("\"Total\",\"\",\"\",\"\",500.00,500.00,\"\",\"\"");
    }

    [Test]
    public async Task ShouldNeutraliseAFormulaInAnAccountNameAndQuoteIt()
    {
        var (school, accounts) = await SetUpAsync("Export Injection", "export-injection.localhost");
        var hostile = await TestApp.SendAsync<Guid>(new CreateLedgerAccountCommand { Code = "1190", Name = "=HYPERLINK(\"http://example.invalid\")", Type = AccountType.Asset });
        await PostAsync(school, new DateOnly(2026, 12, 11), "Hostile name", [new JournalLineInput(hostile, 100m, 0m), new JournalLineInput(accounts["1101"], 0m, 100m)]);

        var csv = await TestApp.SendAsync<string>(new ExportFinancialStatementCsvQuery { Kind = FinancialStatementKind.TrialBalance, From = From, To = To });

        csv.ShouldContain("\"'=HYPERLINK(\"\"http://example.invalid\"\")\"");
        csv.ShouldNotContain(",=HYPERLINK");
    }

    [Test]
    public async Task ShouldRefuseTheExportWithoutTheExportRight()
    {
        var (school, _) = await SetUpAsync("Export Rights", "export-rights.localhost");
        await TestApp.RunAsUserAsync(school, "viewer@export-rights.localhost", TestApp.AdministratorPassword, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<string>(new ExportFinancialStatementCsvQuery { Kind = FinancialStatementKind.TrialBalance, From = From, To = To }));
    }

    [Test]
    public async Task ShouldRefuseAPeriodThatEndsBeforeItStarts()
    {
        await SetUpAsync("Export Period", "export-period.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<string>(new ExportFinancialStatementCsvQuery { Kind = FinancialStatementKind.TrialBalance, From = To, To = From }));
    }

    private static async Task<(int SchoolId, Dictionary<string, Guid> Accounts)> SetUpAsync(string name, string domain)
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync("AE", name, ["en"], "en", "Asia/Dubai", "AED");
        var school = await TestApp.AddSchoolAsync(name, domain, country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var accounts = (await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery())).ToDictionary(a => a.Code, a => a.Id);
        return (school.Id, accounts);
    }

    private static async Task PostAsync(int schoolId, DateOnly date, string narration, IReadOnlyList<JournalLineInput> lines)
    {
        await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = await CampusOfAsync(schoolId),
            Type = VoucherType.Journal,
            EntryDate = date,
            Narration = narration,
            Lines = lines,
        });
    }

    private static async Task<Guid> CampusOfAsync(int schoolId)
    {
        var campusId = await TestApp.MainCampusIdAsync(schoolId);
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }
}
