using EducationPortal.Application.Accounting.Commands.CreateLedgerAccount;
using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostJournalVoucher;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.ExportFinancialStatementExcel;
using EducationPortal.Application.Accounting.Queries.ExportFinancialStatementPdf;
using EducationPortal.Application.Accounting.Queries.GetLedgerAccounts;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using System.IO.Compression;

namespace EducationPortal.Application.FunctionalTests.Accounting;

/// <summary>
/// The PDF and Excel exports of a financial statement (EDP-47): a valid file of each kind, with the export right needed and a
/// period that ends before it starts refused. The exports read the same statement as the CSV export.
/// </summary>
public class ExportFinancialStatementFilesTests : TestBase
{
    private static readonly DateOnly From = new(2026, 12, 1);
    private static readonly DateOnly To = new(2026, 12, 31);

    [Test]
    public async Task ShouldExportThePdfWithAPdfHeader()
    {
        var (school, accounts) = await SetUpAsync("Export Pdf", "export-pdf.localhost");
        await PostAsync(school, new DateOnly(2026, 12, 10), "Electricity", [new JournalLineInput(accounts["5101"], 500m, 0m), new JournalLineInput(accounts["1101"], 0m, 500m)]);

        var pdf = await TestApp.SendAsync<byte[]>(new ExportFinancialStatementPdfQuery { Kind = FinancialStatementKind.TrialBalance, From = From, To = To });

        System.Text.Encoding.ASCII.GetString(pdf, 0, 5).ShouldBe("%PDF-");
    }

    [Test]
    public async Task ShouldExportTheWorkbookAsAnXlsxPackageWithTheStatementSheet()
    {
        var (school, accounts) = await SetUpAsync("Export Excel", "export-excel.localhost");
        await PostAsync(school, new DateOnly(2026, 12, 10), "Electricity", [new JournalLineInput(accounts["5101"], 500m, 0m), new JournalLineInput(accounts["1101"], 0m, 500m)]);

        var xlsx = await TestApp.SendAsync<byte[]>(new ExportFinancialStatementExcelQuery { Kind = FinancialStatementKind.TrialBalance, From = From, To = To });

        using var archive = new ZipArchive(new MemoryStream(xlsx), ZipArchiveMode.Read);
        archive.GetEntry("xl/workbook.xml").ShouldNotBeNull();
        archive.GetEntry("xl/worksheets/sheet1.xml").ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRefuseThePdfAndExcelExportsWithoutTheExportRight()
    {
        var (school, _) = await SetUpAsync("Export Rights Files", "export-rights-files.localhost");
        await TestApp.RunAsUserAsync(school, "viewer@export-rights-files.localhost", TestApp.AdministratorPassword, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<byte[]>(new ExportFinancialStatementPdfQuery { Kind = FinancialStatementKind.TrialBalance, From = From, To = To }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<byte[]>(new ExportFinancialStatementExcelQuery { Kind = FinancialStatementKind.TrialBalance, From = From, To = To }));
    }

    [Test]
    public async Task ShouldRefuseAPdfPeriodThatEndsBeforeItStarts()
    {
        await SetUpAsync("Export Pdf Period", "export-pdf-period.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<byte[]>(new ExportFinancialStatementPdfQuery { Kind = FinancialStatementKind.TrialBalance, From = To, To = From }));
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
