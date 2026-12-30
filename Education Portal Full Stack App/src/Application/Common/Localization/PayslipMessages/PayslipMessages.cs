using System.Globalization;
using System.Resources;

namespace EducationPortal.Application.Common.Localization;

/// <summary>
/// The words printed on a payslip PDF (EDP-59), read in the request's language (ADR-005): English, Arabic or Urdu. The texts
/// are in the .resx files beside this class.
/// </summary>
public static class PayslipMessages
{
    private static readonly ResourceManager Resources = new(typeof(PayslipMessages).FullName!, typeof(PayslipMessages).Assembly);

    /// <summary>Payslip</summary>
    public static string Title => Get(nameof(Title));

    /// <summary>Staff member: {0}</summary>
    public static string StaffMember => Get(nameof(StaffMember));

    /// <summary>Campus: {0}</summary>
    public static string Campus => Get(nameof(Campus));

    /// <summary>Billing month: {0}</summary>
    public static string BillingMonth => Get(nameof(BillingMonth));

    /// <summary>Basic pay: {0}</summary>
    public static string Basic => Get(nameof(Basic));

    /// <summary>Allowances: {0}</summary>
    public static string Allowances => Get(nameof(Allowances));

    /// <summary>Unpaid leave deduction: {0}</summary>
    public static string UnpaidLeave => Get(nameof(UnpaidLeave));

    /// <summary>Loan deductions: {0}</summary>
    public static string LoanDeductions => Get(nameof(LoanDeductions));

    /// <summary>Statutory deductions: {0}</summary>
    public static string StatutoryDeductions => Get(nameof(StatutoryDeductions));

    /// <summary>Net pay: {0}</summary>
    public static string NetPay => Get(nameof(NetPay));

    /// <summary>Approved on {0}.</summary>
    public static string ApprovedOn => Get(nameof(ApprovedOn));

    /// <summary>Not yet approved.</summary>
    public static string NotApproved => Get(nameof(NotApproved));

    private static string Get(string name) =>
        Resources.GetString(name, CultureInfo.CurrentUICulture)
        ?? throw new InvalidOperationException($"The payslip text {name} is missing.");
}
