using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostFeePostings;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Commands.VoidFeeInvoice;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>Voiding a fee invoice (EDP-41): the reason, the payments rule, the ledger reversal and the denial cases.</summary>
public class VoidFeeInvoiceTests : TestBase
{
    [Test]
    public async Task ShouldVoidAnUnpaidInvoiceAndKeepItWithItsReason()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Void Plain", "void-plain.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550801", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        await TestApp.SendAsync(Void(invoice.Id, "Billed to the wrong class"));

        var after = await CollectFeePaymentTests.InvoiceAsync(invoice.Id);
        after.Status.ShouldBe(FeeInvoiceStatus.Voided);
        after.Balance.ShouldBe(0m);
        after.Net.ShouldBe(1000m);
        after.Number.ShouldNotBeNullOrWhiteSpace();
    }

    [Test]
    public async Task ShouldRefuseVoidingAnInvoiceThatHasPayments()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Void Paid", "void-paid.localhost");
        await CollectFeePaymentTests.AdmitAsync("Omar", "Ali", "+15555550802", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Void(invoice.Id, "Duplicate bill")));

        var after = await CollectFeePaymentTests.InvoiceAsync(invoice.Id);
        after.Status.ShouldNotBe(FeeInvoiceStatus.Voided);
        after.Paid.ShouldBe(400m);
    }

    [Test]
    public async Task ShouldRefuseVoidingTheSameInvoiceTwice()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Void Twice", "void-twice.localhost");
        await CollectFeePaymentTests.AdmitAsync("Zara", "Noor", "+15555550803", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync(Void(invoice.Id, "Billed twice"));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Void(invoice.Id, "Billed twice again")));
    }

    [Test]
    public async Task ShouldRefuseAVoidWithoutAReason()
    {
        var validator = new VoidFeeInvoiceCommandValidator();

        var result = await validator.ValidateAsync(new VoidFeeInvoiceCommand { InvoiceId = Guid.NewGuid(), Reason = "   " });

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldRefuseAVoidFromAUserWithoutAccessToTheInvoicesCampus()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Void Denied", "void-denied.localhost");
        await CollectFeePaymentTests.AdmitAsync("Noor", "Saad", "+15555550804", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@void-denied.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveApproveWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(Void(invoice.Id, "Not my campus")));
    }

    [Test]
    public async Task ShouldRefuseAVoidWhenTheFeesModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Void Module Off", "void-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@void-module-off.localhost", TestApp.AdministratorPassword, [EducationPortal.Domain.Constants.Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(Void(Guid.NewGuid(), "Module is off")));
    }

    [Test]
    public async Task ShouldPostAReversingLedgerEntryWhenTheInvoiceWasAlreadyPosted()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Void Ledger", "void-ledger.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await CollectFeePaymentTests.AdmitAsync("Lina", "Haq", "+15555550805", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync(new PostFeePostingsCommand { Now = Now });

        await TestApp.SendAsync(Void(invoice.Id, "Entered in error"));

        var entries = await ReadFeeEntriesAsync(school.Id);
        entries.Count.ShouldBe(2);
        entries.Last().Narration.ShouldContain("Void of fee invoice");
        entries.Last().Amount.ShouldBe(1000m);
        var posting = (await ReadPostingsAsync(school.Id)).Single();
        posting.Status.ShouldBe(FeePostingStatus.Posted);
        posting.JournalEntryId.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldCloseAQueuedPostingSoTheJobNeverBooksAVoidedInvoice()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Void Queued", "void-queued.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await CollectFeePaymentTests.AdmitAsync("Sami", "Rafi", "+15555550806", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        await TestApp.SendAsync(Void(invoice.Id, "Never posted"));
        var result = await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = Now });

        result.Posted.ShouldBe(0);
        (await ReadFeeEntriesAsync(school.Id)).ShouldBeEmpty();
    }

    private static readonly DateTimeOffset Now = new(2026, 4, 10, 6, 0, 0, TimeSpan.Zero);

    private static VoidFeeInvoiceCommand Void(Guid invoiceId, string reason) => new() { InvoiceId = invoiceId, Reason = reason };

    private static async Task<List<JournalEntry>> ReadFeeEntriesAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.JournalEntries.AsNoTracking()
            .Where(e => e.SchoolId == schoolId && e.Source == JournalSource.Fees)
            .OrderBy(e => e.Id)
            .ToListAsync();
    }

    private static async Task<List<FeePosting>> ReadPostingsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.FeePostings.AsNoTracking().Where(p => p.SchoolId == schoolId).OrderBy(p => p.Id).ToListAsync();
    }
}
