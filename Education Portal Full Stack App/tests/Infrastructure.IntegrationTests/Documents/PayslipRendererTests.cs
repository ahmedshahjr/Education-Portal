using System.Text;
using EducationPortal.Application.HrPayroll.Queries.GetPayslip;
using EducationPortal.Infrastructure.Documents;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Documents;

/// <summary>The payslip PDF (EDP-59): the bytes are a valid one-page PDF that carries the pay lines and escapes text.</summary>
public class PayslipRendererTests
{
    [Test]
    public void ShouldWriteAPdfThatCarriesThePayLines()
    {
        var bytes = new PdfPayslipRenderer().Render(Payslip(staffName: "Hina Staff"));

        var text = Encoding.ASCII.GetString(bytes);
        text.ShouldStartWith("%PDF-1.4");
        text.ShouldContain("%%EOF");
        text.ShouldContain("/Count 1");
        text.ShouldContain("(Staff member: Hina Staff)");
        text.ShouldContain("(Billing month: 2027-02)");
        text.ShouldContain("(Basic pay: 1,000.00)");
        text.ShouldContain("(Loan deductions: 100.00)");
        text.ShouldContain("(Net pay: 900.00)");
        text.ShouldContain("(Approved on 2027-02-20.)");
    }

    [Test]
    public void ShouldEscapeTheCharactersThatEndAPdfString()
    {
        var bytes = new PdfPayslipRenderer().Render(Payslip(staffName: @"Hina (Staff) \ Jr"));

        Encoding.ASCII.GetString(bytes).ShouldContain(@"(Staff member: Hina \(Staff\) \\ Jr)");
    }

    private static PayslipDto Payslip(string staffName) => new(
        SchoolName: "Test School",
        CampusName: "Main Campus",
        StaffName: staffName,
        BillingMonth: new DateOnly(2027, 2, 1),
        Basic: 1000m,
        LoanDeductions: 100m,
        NetPay: 900m,
        ApprovedAt: new DateTimeOffset(2027, 2, 20, 9, 0, 0, TimeSpan.Zero));
}
