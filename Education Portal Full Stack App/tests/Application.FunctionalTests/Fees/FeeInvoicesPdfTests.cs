using System.Text;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicesPdf;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>The batch fee invoice PDF of a campus and period (EDP-41): one file, refused to users without the campus.</summary>
public class FeeInvoicesPdfTests : TestBase
{
    [Test]
    public async Task ShouldReturnOnePdfWithTheInvoicesOfTheCampusAndPeriod()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Batch Pdf", "batch-pdf.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550931", "Class 1", campus);
        await CollectFeePaymentTests.AdmitAsync("Omar", "Ali", "+15555550932", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var (content, fileName) = await TestApp.SendAsync<(byte[] Content, string FileName)>(
            new GetFeeInvoicesPdfQuery { CampusId = campus, BillingPeriod = "2026-04" });

        Encoding.ASCII.GetString(content, 0, 4).ShouldBe("%PDF");
        fileName.ShouldBe("fee-invoices-2026-04.pdf");
    }

    [Test]
    public async Task ShouldRefuseAPeriodWithNoInvoices()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Batch Empty", "batch-empty.localhost");

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetFeeInvoicesPdfQuery { CampusId = campus, BillingPeriod = "2026-05" }));
    }

    [Test]
    public async Task ShouldRefuseTheBatchFromAUserWithoutAccessToTheCampus()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Batch Denied", "batch-denied.localhost");
        await CollectFeePaymentTests.AdmitAsync("Noor", "Saad", "+15555550933", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@batch-denied.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveApproveWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetFeeInvoicesPdfQuery { CampusId = campus, BillingPeriod = "2026-04" }));
    }
}
