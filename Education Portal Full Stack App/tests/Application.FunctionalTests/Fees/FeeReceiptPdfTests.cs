using System.Text;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeReceipts;
using EducationPortal.Application.Fees.Queries.GetFeeReceiptPdf;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>The receipts list shows the student and who collected the money, and a receipt prints as a PDF (EDP-42).</summary>
public class FeeReceiptPdfTests : TestBase
{
    [Test]
    public async Task ShouldListTheStudentAndTheCollectorOfEachReceipt()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Receipt List", "receipt-list.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550941", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        var rows = await TestApp.SendAsync<IReadOnlyList<FeeReceiptDto>>(new GetFeeReceiptsQuery { CampusId = campus });

        rows.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            r => r.StudentName.ShouldBe("Ali Khan"),
            r => r.CollectedBy.ShouldNotBeNullOrWhiteSpace());
    }

    [Test]
    public async Task ShouldReturnAOnePagePdfForAReceipt()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Receipt Pdf", "receipt-pdf.localhost");
        await CollectFeePaymentTests.AdmitAsync("Omar", "Ali", "+15555550942", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        var (content, fileName) = await TestApp.SendAsync<(byte[] Content, string FileName)>(new GetFeeReceiptPdfQuery { ReceiptId = receipt.ReceiptId });

        Encoding.ASCII.GetString(content, 0, 4).ShouldBe("%PDF");
        fileName.ShouldBe($"{receipt.Number}.pdf");
    }

    [Test]
    public async Task ShouldRefuseAReceiptPdfFromAUserWithoutAccessToTheCampus()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Receipt Denied", "receipt-denied.localhost");
        await CollectFeePaymentTests.AdmitAsync("Sami", "Rafi", "+15555550943", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@receipt-denied.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveApproveWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetFeeReceiptPdfQuery { ReceiptId = receipt.ReceiptId }));
    }
}
