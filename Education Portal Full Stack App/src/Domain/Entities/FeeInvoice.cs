using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A student's fee invoice for one billing period (the table <c>FeeInvoices</c>, EDP-41). Issued by bulk billing, at most one
/// per student, year and period. Amounts are immutable once issued; late fines accrue on the invoice after its due date.
/// </summary>
public class FeeInvoice : BaseAuditableEntity, ITenantOwned
{
    public const int NumberMaxLength = 20;
    public const int AcademicYearMaxLength = 20;
    public const int BillingPeriodLength = 7;
    public const int VoidReasonMaxLength = 200;

    /// <summary>
    /// The academic year of an opening-balance invoice: what a student already owed when the school joined the portal
    /// (EDP-42, T-006.5). It is never a billed year, so bulk billing does not treat its period as billed.
    /// </summary>
    public const string OpeningBalanceYear = "OPENING";

    private readonly List<FeeInvoiceLine> _lines = [];

    private FeeInvoice()
    {
        // For EF Core.
        Number = string.Empty;
        AcademicYear = string.Empty;
        BillingPeriod = string.Empty;
    }

    /// <summary>Issues an invoice from its lines. The totals are computed here; the lines are not empty.</summary>
    public static FeeInvoice Issue(
        int schoolId,
        int campusId,
        int studentUserDetailsId,
        string academicYear,
        string billingPeriod,
        DateOnly dueDate,
        string number,
        IReadOnlyList<FeeInvoiceLine> lines,
        FeeBillingSnapshot? snapshot = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        ArgumentException.ThrowIfNullOrWhiteSpace(academicYear);
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        if (!BillingPeriodPattern.IsValid(billingPeriod))
        {
            throw new ArgumentException("A billing period is a year and a month, like 2026-04.", nameof(billingPeriod));
        }

        if (lines.Count == 0)
        {
            throw new ArgumentException("An invoice has at least one line.", nameof(lines));
        }

        var invoice = new FeeInvoice
        {
            SchoolId = schoolId,
            CampusId = campusId,
            StudentUserDetailsId = studentUserDetailsId,
            AcademicYear = academicYear.Trim(),
            BillingPeriod = billingPeriod,
            DueDate = dueDate,
            Number = number,
            Status = FeeInvoiceStatus.Issued,
        };
        invoice._lines.AddRange(lines);
        invoice.Gross = lines.Sum(l => l.Amount);
        invoice.Discount = lines.Sum(l => l.Discount);
        invoice.Tax = lines.Sum(l => l.Tax);
        invoice.Net = invoice.Gross - invoice.Discount + invoice.Tax;
        invoice.TaxRateSnapshot = snapshot?.TaxRate ?? 0m;
        invoice.CountryPackCode = snapshot?.CountryPackCode;
        invoice.CountryPackVersion = snapshot?.CountryPackVersion;
        invoice.PreviousArrears = snapshot?.PreviousArrears ?? 0m;
        invoice.Balance = invoice.Net;
        return invoice;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    /// <summary>The student's person record (<see cref="UserDetails"/>).</summary>
    public int StudentUserDetailsId { get; private set; }

    /// <summary>Unique within the school, shown on the invoice.</summary>
    public string Number { get; private set; }

    public string AcademicYear { get; private set; }

    /// <summary>The billing period as <c>yyyy-MM</c>.</summary>
    public string BillingPeriod { get; private set; }

    public DateOnly DueDate { get; private set; }

    public decimal Gross { get; private set; }

    public decimal Discount { get; private set; }

    public decimal Tax { get; private set; }

    /// <summary>Gross less discount plus tax: what this period costs.</summary>
    public decimal Net { get; private set; }

    /// <summary>The country's standard fee tax rate in percent when the invoice was issued.</summary>
    public decimal TaxRateSnapshot { get; private set; }

    /// <summary>The country pack the school was bound to when the invoice was issued.</summary>
    public string? CountryPackCode { get; private set; }

    public int? CountryPackVersion { get; private set; }

    /// <summary>
    /// What the student still owed on earlier invoices when this one was issued. It is shown with the invoice and is not part
    /// of <see cref="Balance"/>: each older invoice keeps its own debt, so nothing is owed twice.
    /// </summary>
    public decimal PreviousArrears { get; private set; }

    public decimal LateFine { get; private set; }

    public decimal Paid { get; private set; }

    public decimal Balance { get; private set; }

    public FeeInvoiceStatus Status { get; private set; }

    /// <summary>Why the invoice was voided (EDP-41). Null until it is voided. Never holds personal data.</summary>
    public string? VoidReason { get; private set; }

    /// <summary>Why the late fine was waived (EDP-41). Null unless it was. A waived invoice takes no further fine.</summary>
    public string? LateFineWaivedReason { get; private set; }

    public IReadOnlyList<FeeInvoiceLine> Lines => _lines.AsReadOnly();

    /// <summary>True for the invoice that carries a student's opening arrears.</summary>
    public bool IsOpeningBalance => AcademicYear == OpeningBalanceYear;

    /// <summary>
    /// Takes a counter payment against the balance. It can not exceed the balance, and a voided invoice takes none. The
    /// status becomes Paid at zero balance; an overdue invoice stays overdue until it is cleared.
    /// </summary>
    public void ApplyPayment(decimal amount)
    {
        if (Status == FeeInvoiceStatus.Voided)
        {
            throw new InvalidOperationException("A voided invoice takes no payment.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        if (amount > Balance)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "A payment can not exceed the balance.");
        }

        Paid += amount;
        Balance -= amount;
        Status = Balance == 0m
            ? FeeInvoiceStatus.Paid
            : Status == FeeInvoiceStatus.Overdue ? FeeInvoiceStatus.Overdue : FeeInvoiceStatus.PartiallyPaid;
    }

    /// <summary>
    /// Gives back a counter payment that was reversed. The balance grows by the amount; the status follows the paid amount and
    /// keeps Overdue while the invoice is overdue.
    /// </summary>
    public void ReverseReceipt(decimal amount)
    {
        if (Status == FeeInvoiceStatus.Voided)
        {
            throw new InvalidOperationException("A voided invoice has no payment to reverse.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        if (amount > Paid)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "A reversal can not exceed the amount paid.");
        }

        Paid -= amount;
        Balance += amount;
        Status = Status == FeeInvoiceStatus.Overdue
            ? FeeInvoiceStatus.Overdue
            : Paid == 0m ? FeeInvoiceStatus.Issued : FeeInvoiceStatus.PartiallyPaid;
    }

    /// <summary>
    /// Voids an invoice that has no payment against it (EDP-41). The invoice is kept, never deleted: its status becomes
    /// Voided, its balance goes to zero, and the reason is kept. An invoice with payments is refused until they are reversed.
    /// </summary>
    public void Void(string reason)
    {
        if (Status == FeeInvoiceStatus.Voided)
        {
            throw new InvalidOperationException("The invoice is already voided.");
        }

        if (Paid != 0m)
        {
            throw new InvalidOperationException("An invoice with payments can not be voided until they are reversed.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > VoidReasonMaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(reason), "The void reason is too long.");
        }

        Status = FeeInvoiceStatus.Voided;
        Balance = 0m;
        VoidReason = reason;
    }

    /// <summary>
    /// Waives the late fine that is not paid yet (EDP-41). What was already paid of it stays. No later sweep adds a new fine.
    /// The caller passes the lines, which the invoice needs to be loaded with.
    /// </summary>
    public void WaiveLateFine(string reason)
    {
        if (Status == FeeInvoiceStatus.Voided)
        {
            throw new InvalidOperationException("A voided invoice has no late fine.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > VoidReasonMaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(reason), "The waiver reason is too long.");
        }

        var paidOfFine = Math.Max(0m, Paid - Net);
        if (LateFine <= paidOfFine)
        {
            throw new InvalidOperationException("There is no unpaid late fine to waive.");
        }

        var left = paidOfFine;
        foreach (var line in _lines)
        {
            var kept = Math.Min(line.LateFine, left);
            line.SetLateFine(kept);
            left -= kept;
        }

        LateFine = paidOfFine;
        Balance = Net + LateFine - Paid;
        LateFineWaivedReason = reason;
        if (Balance == 0m)
        {
            Status = FeeInvoiceStatus.Paid;
        }
    }

    /// <summary>
    /// Accrues the late fines of an unpaid invoice that is past its due date: each line adds its own capped fine for the days
    /// overdue. Idempotent for the same day: the fine is recomputed, never added twice.
    /// </summary>
    public void AccrueLateFines(DateOnly today)
    {
        if (Status is FeeInvoiceStatus.Voided or FeeInvoiceStatus.Paid || Balance - LateFine <= 0m || today <= DueDate)
        {
            return;
        }

        var daysOverdue = today.DayNumber - DueDate.DayNumber;
        var fine = 0m;
        foreach (var line in _lines)
        {
            if (LateFineWaivedReason is null)
            {
                line.SetLateFine(line.LateFineFor(daysOverdue));
            }

            fine += line.LateFine;
        }

        LateFine = fine;
        Balance = Net + LateFine - Paid;
        Status = FeeInvoiceStatus.Overdue;
    }

    /// <summary>Checks a billing period text, <c>yyyy-MM</c>.</summary>
    public static class BillingPeriodPattern
    {
        public static bool IsValid(string? period) =>
            period is { Length: BillingPeriodLength } && DateOnly.TryParseExact(period + "-01", "yyyy-MM-dd", out _);
    }
}
