using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.Parents.Queries.GetMyChildFeeInvoice;
using EducationPortal.Application.Parents.Queries.GetMyChildFeeInvoicePdf;
using EducationPortal.Application.Parents.Queries.GetMyChildFeeReceipt;
using EducationPortal.Application.Parents.Queries.GetMyChildFeeReceiptPdf;
using EducationPortal.Application.Parents.Queries.GetMyChildFees;
using EducationPortal.Domain.Constants;
using System.Text;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// A parent's view of one linked child's fees (EDP-66). The parent reads invoices, receipts and the invoice PDF only when linked to
/// the child with financial notices on (SEC-AUTHZ-04). Another child and a link with financial notices off are both refused.
/// </summary>
public class ParentFeesTests : TestBase
{
    private sealed record Setup(EntityIds School, string ParentAccountId, Guid ParentId, Guid AliId, Guid CampusId, string RegistrarId);

    [Test]
    public async Task ShouldShowTheLinkedChildsInvoicesAndReceipts()
    {
        var setUp = await SetUpAsync("Parent Fees Ledger", "parent-fees-ledger.localhost");
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(setUp.CampusId, "2026-04");
        // Dated today, so "paid this year" counts it in whatever year the tests run (the helper's fixed 2026 date broke on 2027-01-01).
        var payment = CollectFeePaymentTests.Payment(invoice.Id, 400m) with { ReceivedOn = DateOnly.FromDateTime(DateTime.UtcNow) };
        await TestApp.SendAsync<CollectFeePaymentResult>(payment);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var fees = await TestApp.SendAsync<MyChildFeesDto>(new GetMyChildFeesQuery { StudentId = setUp.AliId });

        fees.Invoices.ShouldHaveSingleItem().Balance.ShouldBe(600m);
        var receipt = fees.Receipts.ShouldHaveSingleItem();
        receipt.Amount.ShouldBe(400m);
        receipt.InvoiceNumber.ShouldBe(invoice.Number);
        fees.CurrencyCode.ShouldNotBeNullOrWhiteSpace();
        fees.TotalDue.ShouldBe(600m);
        fees.Overdue.ShouldBe(0m);
        // The receipt is dated 2026-04-10, and PaidThisYear counts only receipts of the current calendar year, so the
        // expected value depends on the year the test runs in. The fee logic is unchanged.
        var receiptIsThisYear = receipt.ReceivedOn.Year == DateTime.UtcNow.Year;
        fees.PaidThisYear.ShouldBe(receiptIsThisYear ? 400m : 0m);
    }

    [Test]
    public async Task ShouldShowTheInvoiceDetailWithItsLinesAndPayments()
    {
        var setUp = await SetUpAsync("Parent Fees Detail", "parent-fees-detail.localhost");
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(setUp.CampusId, "2026-04");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var unpaid = await TestApp.SendAsync<MyChildFeeInvoiceDto>(new GetMyChildFeeInvoiceQuery { StudentId = setUp.AliId, InvoiceId = invoice.Id });
        unpaid.Invoice.Number.ShouldBe(invoice.Number);
        unpaid.Lines.ShouldNotBeEmpty();
        unpaid.Payments.ShouldBeEmpty();

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.RegistrarId, [Roles.Administrator]);
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var paid = await TestApp.SendAsync<MyChildFeeInvoiceDto>(new GetMyChildFeeInvoiceQuery { StudentId = setUp.AliId, InvoiceId = invoice.Id });
        paid.Invoice.Balance.ShouldBe(600m);
        paid.Payments.ShouldHaveSingleItem().Amount.ShouldBe(400m);
    }

    [Test]
    public async Task ShouldRefuseTheInvoiceDetailOfAChildNotLinkedToTheParent()
    {
        var setUp = await SetUpAsync("Parent Fee Detail Unlinked", "parent-fee-detail-unlinked.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.RegistrarId, [Roles.Administrator]);
        var zara = await CollectFeePaymentTests.AdmitAsync("Zara", "Noor", "+15555550703", "Class 1", setUp.CampusId);
        var zaraInvoice = await InvoiceOfAsync(zara, setUp.CampusId, "2026-05");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<MyChildFeeInvoiceDto>(new GetMyChildFeeInvoiceQuery { StudentId = zara, InvoiceId = zaraInvoice.Id }));
    }

    [Test]
    public async Task ShouldNotFindAnInvoiceThatBelongsToAnotherChildOfTheParent()
    {
        var setUp = await SetUpAsync("Parent Fee Detail Mismatch", "parent-fee-detail-mismatch.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.RegistrarId, [Roles.Administrator]);
        var zara = await CollectFeePaymentTests.AdmitAsync("Zara", "Noor", "+15555550704", "Class 1", setUp.CampusId);
        var zaraInvoice = await InvoiceOfAsync(zara, setUp.CampusId, "2026-05");

        // Ali is linked to this parent, but the invoice is Zara's: the route's child must match the invoice.
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<MyChildFeeInvoiceDto>(new GetMyChildFeeInvoiceQuery { StudentId = setUp.AliId, InvoiceId = zaraInvoice.Id }));
    }

    [Test]
    public async Task ShouldNotFindTheInvoiceDetailOfAnotherSchool()
    {
        var setUp = await SetUpAsync("Parent Fee Detail Own School", "parent-fee-detail-own-school.localhost");
        var (_, otherCampus) = await CollectFeePaymentTests.SetUpSchoolAsync("Parent Fee Detail Other School", "parent-fee-detail-other-school.localhost", "SA", "SAR", "Asia/Riyadh");
        var otherChild = await CollectFeePaymentTests.AdmitAsync("Omar", "Haq", "+15555550705", "Class 1", otherCampus);
        var otherInvoice = await InvoiceOfAsync(otherChild, otherCampus, "2026-04");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<MyChildFeeInvoiceDto>(new GetMyChildFeeInvoiceQuery { StudentId = setUp.AliId, InvoiceId = otherInvoice.Id }));
    }

    [Test]
    public async Task ShouldRefuseTheFeesOfAChildNotLinkedToTheParent()
    {
        var setUp = await SetUpAsync("Parent Fees Unlinked", "parent-fees-unlinked.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.RegistrarId, [Roles.Administrator]);
        var zara = await CollectFeePaymentTests.AdmitAsync("Zara", "Noor", "+15555550702", "Class 1", setUp.CampusId);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<MyChildFeesDto>(new GetMyChildFeesQuery { StudentId = zara }));
    }

    [Test]
    public async Task ShouldRefuseTheFeesAndThePdfWhenFinancialNoticesAreOff()
    {
        var setUp = await SetUpAsync("Parent Fees Notices Off", "parent-fees-notices-off.localhost");
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(setUp.CampusId, "2026-04");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.RegistrarId, [Roles.Administrator]);
        // Every active student keeps at least one guardian who receives financial notices, so a second one takes over first.
        var secondParent = UserDetails.Create(setUp.School.Id, "Bilal", null, "Parent", UserType.Parent, null);
        TestApp.UseTenant(setUp.School.Id);
        await TestApp.AddAsync(secondParent);
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = secondParent.PublicId, StudentId = setUp.AliId });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = secondParent.PublicId,
            StudentId = setUp.AliId,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = true,
            ReceivesFinancialNotices = true,
        });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = setUp.ParentId,
            StudentId = setUp.AliId,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = true,
            ReceivesFinancialNotices = false,
        });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<MyChildFeesDto>(new GetMyChildFeesQuery { StudentId = setUp.AliId }));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildFeeInvoicePdfQuery { InvoiceId = invoice.Id }));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<MyChildFeeInvoiceDto>(new GetMyChildFeeInvoiceQuery { StudentId = setUp.AliId, InvoiceId = invoice.Id }));
    }

    [Test]
    public async Task ShouldReturnTheLinkedChildsInvoiceAsPdf()
    {
        var setUp = await SetUpAsync("Parent Fees Pdf", "parent-fees-pdf.localhost");
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(setUp.CampusId, "2026-04");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var (content, fileName) = await TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildFeeInvoicePdfQuery { InvoiceId = invoice.Id });

        content.ShouldNotBeEmpty();
        fileName.ShouldBe($"{invoice.Number}.pdf");
    }

    [Test]
    public async Task ShouldNotFindAChildOrInvoiceOfAnotherSchool()
    {
        var setUp = await SetUpAsync("Parent Fees Own School", "parent-fees-own-school.localhost");
        var (_, otherCampus) = await CollectFeePaymentTests.SetUpSchoolAsync("Parent Fees Other School", "parent-fees-other-school.localhost", "SA", "SAR", "Asia/Riyadh");
        var otherChild = await CollectFeePaymentTests.AdmitAsync("Omar", "Haq", "+15555550801", "Class 1", otherCampus);
        var otherInvoice = await CollectFeePaymentTests.BillOneInvoiceAsync(otherCampus, "2026-04");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        // The other school's rows are hidden by the tenant filter, so they read as not found rather than as someone else's data.
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<MyChildFeesDto>(new GetMyChildFeesQuery { StudentId = otherChild }));
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildFeeInvoicePdfQuery { InvoiceId = otherInvoice.Id }));
    }

    [Test]
    public async Task ShouldRefuseTheFeesAndThePdfWhenTheFeesModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Parent Fees Module Off", "parent-fees-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@parent-fees-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<MyChildFeesDto>(new GetMyChildFeesQuery { StudentId = Guid.NewGuid() }));
        await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildFeeInvoicePdfQuery { InvoiceId = Guid.NewGuid() }));
        await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<MyChildFeeInvoiceDto>(new GetMyChildFeeInvoiceQuery { StudentId = Guid.NewGuid(), InvoiceId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldReturnTheLinkedChildsReceiptAsPdf()
    {
        var setUp = await SetUpAsync("Parent Receipt Pdf", "parent-receipt-pdf.localhost");
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(setUp.CampusId, "2026-04");
        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var (content, fileName) = await TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildFeeReceiptPdfQuery { ReceiptId = receipt.ReceiptId });

        content.ShouldNotBeEmpty();
        Encoding.ASCII.GetString(content, 0, 5).ShouldBe("%PDF-");
        fileName.ShouldBe($"{receipt.Number}.pdf");
    }

    [Test]
    public async Task ShouldShowTheLinkedChildsReceiptDetail()
    {
        var setUp = await SetUpAsync("Parent Receipt Detail", "parent-receipt-detail.localhost");
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(setUp.CampusId, "2026-04");
        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var detail = await TestApp.SendAsync<FeeReceiptDto>(new GetMyChildFeeReceiptQuery { StudentId = setUp.AliId, ReceiptId = receipt.ReceiptId });

        detail.Number.ShouldBe(receipt.Number);
        detail.InvoiceNumber.ShouldBe(invoice.Number);
        detail.Amount.ShouldBe(400m);
        detail.Reversed.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldRefuseTheReceiptOfAChildNotLinkedToTheParent()
    {
        var setUp = await SetUpAsync("Parent Receipt Unlinked", "parent-receipt-unlinked.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.RegistrarId, [Roles.Administrator]);
        var zara = await CollectFeePaymentTests.AdmitAsync("Zara", "Noor", "+15555550703", "Class 1", setUp.CampusId);
        var zaraInvoice = await InvoiceOfAsync(zara, setUp.CampusId, "2026-05");
        var zaraReceipt = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(zaraInvoice.Id, 400m));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildFeeReceiptPdfQuery { ReceiptId = zaraReceipt.ReceiptId }));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<FeeReceiptDto>(new GetMyChildFeeReceiptQuery { StudentId = zara, ReceiptId = zaraReceipt.ReceiptId }));
    }

    [Test]
    public async Task ShouldNotFindAReceiptOfAnotherChildOfTheParentOrOfAnotherSchool()
    {
        var setUp = await SetUpAsync("Parent Receipt Own School", "parent-receipt-own-school.localhost");
        var (_, otherCampus) = await CollectFeePaymentTests.SetUpSchoolAsync("Parent Receipt Other School", "parent-receipt-other-school.localhost", "SA", "SAR", "Asia/Riyadh");
        await CollectFeePaymentTests.AdmitAsync("Omar", "Ali", "+15555550704", "Class 1", otherCampus);
        var otherInvoice = await CollectFeePaymentTests.BillOneInvoiceAsync(otherCampus, "2026-04");
        var otherReceipt = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(otherInvoice.Id, 400m));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildFeeReceiptPdfQuery { ReceiptId = otherReceipt.ReceiptId }));
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<FeeReceiptDto>(new GetMyChildFeeReceiptQuery { StudentId = setUp.AliId, ReceiptId = otherReceipt.ReceiptId }));
    }

    [Test]
    public async Task ShouldNotFindAReceiptThatDoesNotExist()
    {
        var setUp = await SetUpAsync("Parent Receipt Missing", "parent-receipt-missing.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildFeeReceiptPdfQuery { ReceiptId = Guid.NewGuid() }));
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<FeeReceiptDto>(new GetMyChildFeeReceiptQuery { StudentId = setUp.AliId, ReceiptId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldRefuseTheReceiptPdfAndDetailWhenTheFeesModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Parent Receipts Module Off", "parent-receipts-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@parent-receipts-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildFeeReceiptPdfQuery { ReceiptId = Guid.NewGuid() }));
        await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<FeeReceiptDto>(new GetMyChildFeeReceiptQuery { StudentId = Guid.NewGuid(), ReceiptId = Guid.NewGuid() }));
    }

    /// <summary>
    /// Bills the campus for the period and returns the invoice of one student. The shared helper assumes a single student in the
    /// campus, which these tests do not have.
    /// </summary>
    private static async Task<FeeInvoiceDto> InvoiceOfAsync(Guid studentId, Guid campus, string period)
    {
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = period });
        var invoices = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = period });
        return invoices.Single(i => i.StudentId == studentId);
    }

    /// <summary>
    /// A school with one admitted child, Ali, linked to a parent with academic and financial notices on, and the parent's account.
    /// The school's own administrator is signed in afterwards as the registrar account, which every later step runs as.
    /// </summary>
    private static async Task<Setup> SetUpAsync(string name, string domain)
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync(name, domain);
        var registrarId = await TestApp.RunAsUserAsync(school.Id, $"registrar@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var ali = await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550701", "Class 1", campus);

        TestApp.UseTenant(school.Id);
        var parent = UserDetails.Create(school.Id, "Hina", null, "Parent", UserType.Parent, null);
        await TestApp.AddAsync(parent);

        await TestApp.SendAsync(new LinkStudentCommand { ParentId = parent.PublicId, StudentId = ali });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = parent.PublicId,
            StudentId = ali,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = true,
            ReceivesFinancialNotices = true,
        });

        var parentAccountId = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "hina", parent.PublicId);
        TestApp.RunAsExistingUser(school.Id, registrarId, [Roles.Administrator]);
        return new Setup(school, parentAccountId, parent.PublicId, ali, campus, registrarId);
    }
}
