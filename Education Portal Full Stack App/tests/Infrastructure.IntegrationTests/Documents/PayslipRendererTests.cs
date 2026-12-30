using System.Globalization;
using System.Text;
using EducationPortal.Application.HrPayroll.Queries.GetPayslip;
using EducationPortal.Infrastructure.Documents;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Documents;

/// <summary>The payslip PDF (EDP-59): the lines carry the pay in the request's language, and the PDF embeds the fonts for Arabic and Urdu.</summary>
public class PayslipRendererTests
{
    [Test]
    public void ShouldCarryThePayLines()
    {
        using var scope = new UiCulture("en-US");

        var lines = PayslipLines.Of(Payslip(staffName: "Hina Staff", unpaidLeave: 33.33m, netPay: 866.67m)).Select(l => l.Text).ToList();

        lines.ShouldContain("Staff member: Hina Staff");
        lines.ShouldContain("Billing month: 2027-02");
        lines.ShouldContain("Basic pay: 1,000.00");
        lines.ShouldContain("Allowances: 0.00");
        lines.ShouldContain("Unpaid leave deduction: 33.33");
        lines.ShouldContain("Loan deductions: 100.00");
        lines.ShouldContain("Statutory deductions: 40.00");
        lines.ShouldContain("Net pay: 866.67");
        lines.ShouldContain("Approved on 2027-02-20.");
    }

    [TestCase("ar-SA", "قسيمة الراتب", "صافي الراتب: 900.00")]
    [TestCase("ur-PK", "تنخواہ کی رسید", "خالص تنخواہ: 900.00")]
    public void ShouldPrintTheLabelsInTheRequestsLanguage(string culture, string title, string netPay)
    {
        using var scope = new UiCulture(culture);

        var lines = PayslipLines.Of(Payslip(staffName: "حناء خان")).Select(l => l.Text).ToList();

        lines.ShouldContain(title);
        lines.ShouldContain(netPay);
    }

    [TestCase("en-US")]
    [TestCase("ar-SA")]
    [TestCase("ur-PK")]
    public void ShouldWriteAOnePagePdfWithANonLatinNameAndEmbeddedFonts(string culture)
    {
        using var scope = new UiCulture(culture);

        var bytes = new PdfPayslipRenderer().Render(Payslip(staffName: "حناء خان"));

        var text = Encoding.ASCII.GetString(bytes);
        text.ShouldStartWith("%PDF-");
        text.ShouldContain("/CIDFontType2");
        text.ShouldContain("/Count 1");
    }

    private sealed class UiCulture : IDisposable
    {
        private readonly CultureInfo _previous = CultureInfo.CurrentUICulture;

        public UiCulture(string name) => CultureInfo.CurrentUICulture = new CultureInfo(name);

        public void Dispose() => CultureInfo.CurrentUICulture = _previous;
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
