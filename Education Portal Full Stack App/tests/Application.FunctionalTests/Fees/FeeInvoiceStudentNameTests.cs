using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>The student's name on a fee invoice list row (EDP-41): it comes back with the invoice, for the campus the user can see.</summary>
public class FeeInvoiceStudentNameTests : TestBase
{
    [Test]
    public async Task ShouldReturnTheStudentNameWithEachInvoiceOfTheCampus()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Invoice Names", "invoice-names.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550901", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var rows = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { CampusId = campus });

        rows.Count.ShouldBe(1);
        rows[0].StudentName.ShouldBe("Ali Khan");
    }
}
