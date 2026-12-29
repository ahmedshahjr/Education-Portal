using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One fee head on a fee invoice (the table <c>FeeInvoiceLines</c>, EDP-41). It keeps the late-fine rule of its schedule as it
/// was when billed, so a later schedule change does not alter an issued invoice.
/// </summary>
public class FeeInvoiceLine : BaseAuditableEntity, ITenantOwned
{
    private FeeInvoiceLine()
    {
        // For EF Core.
    }

    /// <summary>
    /// Creates a line. The discount is not more than the amount, and the tax and fine rules are not negative. The tax is charged
    /// on the amount after the discount, rounded to the currency's minor unit, so <see cref="Net"/> is what the line costs.
    /// </summary>
    public static FeeInvoiceLine Create(int schoolId, int invoiceId, int feeHeadId, decimal amount, decimal discount, decimal lateFeePerDay, decimal lateFeeCap, decimal taxRate = 0m, int decimals = 2)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(feeHeadId);
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        ArgumentOutOfRangeException.ThrowIfNegative(discount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(discount, amount);
        ArgumentOutOfRangeException.ThrowIfNegative(lateFeePerDay);
        ArgumentOutOfRangeException.ThrowIfNegative(lateFeeCap);
        ArgumentOutOfRangeException.ThrowIfNegative(taxRate);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(taxRate, Country.MaxFeeTaxRate);

        var tax = decimal.Round((amount - discount) * taxRate / 100m, decimals, MidpointRounding.AwayFromZero);

        return new FeeInvoiceLine
        {
            SchoolId = schoolId,
            InvoiceId = invoiceId,
            FeeHeadId = feeHeadId,
            Amount = amount,
            Discount = discount,
            TaxRate = taxRate,
            Tax = tax,
            Net = amount - discount + tax,
            LateFeePerDay = lateFeePerDay,
            LateFeeCap = lateFeeCap,
        };
    }

    public int SchoolId { get; private set; }

    public int InvoiceId { get; private set; }

    public int FeeHeadId { get; private set; }

    public decimal Amount { get; private set; }

    public decimal Discount { get; private set; }

    /// <summary>The tax rate in percent as it was when billed (EDP-41). Zero for exempt and zero-rated fee heads.</summary>
    public decimal TaxRate { get; private set; }

    public decimal Tax { get; private set; }

    /// <summary>The amount after the discount, plus tax.</summary>
    public decimal Net { get; private set; }

    public decimal LateFeePerDay { get; private set; }

    /// <summary>The most this line's late fine can add. Zero means no cap.</summary>
    public decimal LateFeeCap { get; private set; }

    public decimal LateFine { get; private set; }

    /// <summary>The fine for the days overdue: the daily fine times the days, capped when there is a cap.</summary>
    public decimal LateFineFor(int daysOverdue)
    {
        if (daysOverdue <= 0 || LateFeePerDay <= 0m)
        {
            return 0m;
        }

        var fine = LateFeePerDay * daysOverdue;
        return LateFeeCap > 0m && fine > LateFeeCap ? LateFeeCap : fine;
    }

    public void SetLateFine(decimal fine) => LateFine = fine;
}
