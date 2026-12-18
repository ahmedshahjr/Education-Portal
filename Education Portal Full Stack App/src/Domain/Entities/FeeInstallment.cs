using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>One part of a fee invoice paid in installments (the table <c>FeeInstallments</c>, EDP-41).</summary>
public class FeeInstallment : BaseAuditableEntity, ITenantOwned
{
    public const int MinCount = 2;
    public const int MaxCount = 6;

    private FeeInstallment()
    {
        // For EF Core.
    }

    /// <summary>
    /// Splits a total into <paramref name="count"/> installments in minor units. The first installment takes the remainder, so
    /// the parts add up to the total exactly. The count is 2 to 6.
    /// </summary>
    public static decimal[] Split(decimal total, int count, int decimals)
    {
        if (count is < MinCount or > MaxCount)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "An invoice splits into 2 to 6 installments.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(total);
        ArgumentOutOfRangeException.ThrowIfNegative(decimals);

        var factor = (decimal)Math.Pow(10, decimals);
        var minor = decimal.Round(total * factor, 0, MidpointRounding.AwayFromZero);
        var each = decimal.Truncate(minor / count);
        var remainder = minor - each * count;

        var parts = new decimal[count];
        for (var i = 0; i < count; i++)
        {
            parts[i] = each / factor;
        }

        parts[0] += remainder / factor;
        return parts;
    }

    /// <summary>Creates an installment of an invoice.</summary>
    public static FeeInstallment Create(int schoolId, int invoiceId, int sequence, decimal amount, DateOnly dueDate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(invoiceId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        return new FeeInstallment { SchoolId = schoolId, InvoiceId = invoiceId, Sequence = sequence, Amount = amount, DueDate = dueDate };
    }

    public int SchoolId { get; private set; }

    public int InvoiceId { get; private set; }

    /// <summary>1 for the first installment.</summary>
    public int Sequence { get; private set; }

    public decimal Amount { get; private set; }

    public DateOnly DueDate { get; private set; }
}
