using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Queries.GetFeeInvoiceDetail;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>The invoice detail (EDP-41): its fee head lines and the receipts against it, for a campus the user may see.</summary>
public class FeeInvoiceDetailTests : TestBase
{
    [Test]
    public async Task ShouldReturnTheLinesAndTheReceiptsOfTheInvoice()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Invoice Detail", "invoice-detail.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550921", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        var detail = await TestApp.SendAsync<FeeInvoiceDetailDto>(new GetFeeInvoiceDetailQuery { InvoiceId = invoice.Id });

        detail.Number.ShouldBe(invoice.Number);
        detail.StudentName.ShouldBe("Ali Khan");
        detail.Balance.ShouldBe(600m);
        detail.Lines.ShouldNotBeEmpty();
        detail.Lines.Sum(l => l.Net).ShouldBe(detail.Net);
        detail.Receipts.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            r => r.Amount.ShouldBe(400m),
            r => r.Number.ShouldStartWith("RCP-"));
    }

    [Test]
    public async Task ShouldRefuseTheDetailFromAUserWithoutAccessToTheInvoicesCampus()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Detail Denied", "detail-denied.localhost");
        await CollectFeePaymentTests.AdmitAsync("Noor", "Saad", "+15555550922", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@detail-denied.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveApproveWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new GetFeeInvoiceDetailQuery { InvoiceId = invoice.Id }));
    }
}
