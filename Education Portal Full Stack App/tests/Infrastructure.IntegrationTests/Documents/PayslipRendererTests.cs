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

    [Test]
    public void ShouldPrintTheUnpaidLeaveDeductionAndTheAllowances()
    {
        var bytes = new PdfPayslipRenderer().Render(Payslip(staffName: "Hina Staff", unpaidLeave: 33.33m, netPay: 866.67m));

        var text = Encoding.ASCII.GetString(bytes);
        text.ShouldContain("(Unpaid leave deduction: 33.33)");
        text.ShouldContain("(Allowances: 0.00)");
        text.ShouldContain("(Net pay: 866.67)");
        text.ShouldContain("(Statutory deductions: 40.00)");
    }

    [Test]
    public void ShouldRenderTheSignedInStaffMembersPayslipWithANonLatinName()
    {
        // A self-service payslip (EDP-63) goes through the same renderer, so an Urdu or Arabic name must not break it.
        var bytes = new PdfPayslipRenderer().Render(Payslip(staffName: "حناء خان"));

        var text = Encoding.ASCII.GetString(bytes);
        text.ShouldStartWith("%PDF-1.4");
        text.ShouldContain("%%EOF");
        text.ShouldContain("/Count 1");
    }

    private static PayslipDto Payslip(string staffName, decimal unpaidLeave = 0m, decimal netPay = 900m) => new(
        SchoolName: "Test School",
        CampusName: "Main Campus",
        StaffName: staffName,
        BillingMonth: new DateOnly(2027, 2, 1),
        Basic: 1000m,
        Allowances: 0m,
        UnpaidLeave: unpaidLeave,
        LoanDeductions: 100m,
        StatutoryDeductions: 40m,
        NetPay: netPay,
        ApprovedAt: new DateTimeOffset(2027, 2, 20, 9, 0, 0, TimeSpan.Zero));
}
