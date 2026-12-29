using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostFeePostings;
using EducationPortal.Application.Countries.Commands.UpdateCountryRegionalSettings;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.CreateFeeSchedule;
using EducationPortal.Application.Fees.Commands.VoidFeeInvoice;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoiceDetail;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.FunctionalTests.Accounting;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>Tax, the billing snapshot and earlier arrears on fee invoices (EDP-41).</summary>
public class FeeInvoiceTaxTests : TestBase
{
    [Test]
    public async Task ShouldTaxStandardRatedHeadsOnlyAndKeepTheRateWithTheInvoice()
    {
        var (_, campus) = await SetUpAsync("Tax Mixed", "tax-mixed.localhost", taxRate: 5m);
        await FeePostingFixtures.AdmitAsync("Aisha", "Noor", "+971501110001", "Class 1", campus);

        var invoice = await BillAsync(campus, "2026-04");

        // 1000 standard rated at 5% and 200 exempt.
        invoice.Gross.ShouldBe(1200m);
        invoice.Tax.ShouldBe(50m);
        invoice.Net.ShouldBe(1250m);
        invoice.Balance.ShouldBe(1250m);
        var detail = await TestApp.SendAsync<FeeInvoiceDetailDto>(new GetFeeInvoiceDetailQuery { InvoiceId = invoice.Id });
        detail.TaxRate.ShouldBe(5m);
        detail.CountryPackCode.ShouldBe("AE");
        detail.CountryPackVersion.ShouldBe(1);
        detail.Lines.Single(l => l.FeeHeadName == "Tuition").Tax.ShouldBe(50m);
        detail.Lines.Single(l => l.FeeHeadName == "Books").Tax.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldChargeNoTaxWhenTheCountryHasNoRate()
    {
        var (_, campus) = await SetUpAsync("Tax Zero", "tax-zero.localhost", taxRate: 0m);
        await FeePostingFixtures.AdmitAsync("Aisha", "Noor", "+971501110002", "Class 1", campus);

        var invoice = await BillAsync(campus, "2026-04");

        invoice.Tax.ShouldBe(0m);
        invoice.Net.ShouldBe(1200m);
    }

    [Test]
    public async Task ShouldPostTheTaxToTheTaxPayableAccountAndReverseItOnVoid()
    {
        var (school, campus) = await SetUpAsync("Tax Ledger", "tax-ledger.localhost", taxRate: 5m);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await FeePostingFixtures.AdmitAsync("Aisha", "Noor", "+971501110003", "Class 1", campus);
        var invoice = await BillAsync(campus, "2026-04");

        await TestApp.SendAsync(new PostFeePostingsCommand { Now = FeePostingFixtures.Now });
        await TestApp.SendAsync(new VoidFeeInvoiceCommand { InvoiceId = invoice.Id, Reason = "Entered in error" });

        var entries = await ReadEntriesAsync(school.Id);
        entries.Count.ShouldBe(2);
        entries[0].Lines.ShouldContain(l => l.Code == "1201" && l.Debit == 1250m);
        entries[0].Lines.ShouldContain(l => l.Code == "4101" && l.Credit == 1200m);
        entries[0].Lines.ShouldContain(l => l.Code == "2105" && l.Credit == 50m);
        entries[1].Lines.ShouldContain(l => l.Code == "1201" && l.Credit == 1250m);
        entries[1].Lines.ShouldContain(l => l.Code == "4101" && l.Debit == 1200m);
        entries[1].Lines.ShouldContain(l => l.Code == "2105" && l.Debit == 50m);
    }

    [Test]
    public async Task ShouldShowEarlierArrearsWithoutAddingThemToTheBalance()
    {
        var (_, campus) = await SetUpAsync("Tax Arrears", "tax-arrears.localhost", taxRate: 0m);
        await FeePostingFixtures.AdmitAsync("Aisha", "Noor", "+971501110004", "Class 1", campus);
        var april = await BillAsync(campus, "2026-04");
        var may = await BillAsync(campus, "2026-05");

        april.PreviousArrears.ShouldBe(0m);
        may.PreviousArrears.ShouldBe(1200m);
        may.Balance.ShouldBe(1200m);
    }

    [Test]
    public async Task ShouldNotCountAVoidedInvoiceAsArrears()
    {
        var (_, campus) = await SetUpAsync("Tax Voided Arrears", "tax-voided.localhost", taxRate: 0m);
        await FeePostingFixtures.AdmitAsync("Aisha", "Noor", "+971501110005", "Class 1", campus);
        var april = await BillAsync(campus, "2026-04");
        await TestApp.SendAsync(new VoidFeeInvoiceCommand { InvoiceId = april.Id, Reason = "Entered in error" });

        var may = await BillAsync(campus, "2026-05");

        may.PreviousArrears.ShouldBe(0m);
    }

    [TestCase(0, true)]
    [TestCase(100, true)]
    [TestCase(-0.01, false)]
    [TestCase(100.01, false)]
    public async Task ShouldLimitTheTaxRateToZeroToOneHundred(double rate, bool valid)
    {
        var validator = new UpdateCountryRegionalSettingsCommandValidator();

        var result = await validator.ValidateAsync(new UpdateCountryRegionalSettingsCommand { Id = Guid.NewGuid(), FeeTaxRate = (decimal)rate });

        result.IsValid.ShouldBe(valid);
    }

    private static async Task<(EntityIds School, Guid Campus)> SetUpAsync(string name, string domain, decimal taxRate)
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync("AE", name, ["en"], "en", "Asia/Dubai", "AED");
        await TestApp.SendAsync(new UpdateCountryRegionalSettingsCommand { Id = country.PublicId, CurrencyDecimals = 2, FeeTaxRate = taxRate });
        var school = await TestApp.AddSchoolAsync(name, domain, country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Fees, ModuleCode.UsersRoles, ModuleCode.Accounting]);
        await BindPackAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await FeePostingFixtures.CampusOfAsync(school.Id);
        await AddFeeAsync(campus, "TUITION", "Tuition", FeeTaxClassification.StandardRated, 1000m);
        await AddFeeAsync(campus, "BOOKS", "Books", FeeTaxClassification.Exempt, 200m);
        return (school, campus);
    }

    private static async Task BindPackAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var school = await context.Schools.SingleAsync(s => s.Id == schoolId);
        school.BindCountryPack("AE", 1);
        await context.SaveChangesAsync(CancellationToken.None);
    }

    private static async Task AddFeeAsync(Guid campus, string code, string name, FeeTaxClassification tax, decimal amount)
    {
        var head = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = code, Name = name, TaxClassification = tax });
        await TestApp.SendAsync<Guid>(new CreateFeeScheduleCommand
        {
            CampusId = campus,
            AcademicYear = "2026-27",
            Level = ClassLevel.Class1,
            FeeHeadId = head,
            Amount = amount,
            DueDay = 5,
            LateFeePerDay = 0m,
            LateFeeCap = 0m,
            SiblingDiscountPercent = 0m,
        });
    }

    private static async Task<FeeInvoiceDto> BillAsync(Guid campus, string period)
    {
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = period });
        var invoices = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = period });
        return invoices.Single();
    }

    private static async Task<List<PostedEntry>> ReadEntriesAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var entries = await context.JournalEntries.AsNoTracking()
            .Include(e => e.Lines)
            .Where(e => e.SchoolId == schoolId && e.Source == JournalSource.Fees)
            .OrderBy(e => e.Id)
            .ToListAsync();
        var codes = await context.LedgerAccounts.AsNoTracking().Where(a => a.SchoolId == schoolId).ToDictionaryAsync(a => a.Id, a => a.Code);
        return entries.Select(e => new PostedEntry(e.Lines.Select(l => (codes[l.LedgerAccountId], l.Debit, l.Credit)).ToList())).ToList();
    }

    private sealed record PostedEntry(List<(string Code, decimal Debit, decimal Credit)> Lines);
}
