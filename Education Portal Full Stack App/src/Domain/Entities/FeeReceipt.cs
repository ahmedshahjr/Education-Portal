using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A counter payment against a fee invoice (the table <c>FeeReceipts</c>, EDP-42). Receipts are immutable: a wrong receipt is
/// reversed by a later entry, never edited. The idempotency key makes a repeated submit return the same receipt.
/// </summary>
public class FeeReceipt : BaseAuditableEntity, ITenantOwned
{
    public const int NumberMaxLength = 24;
    public const int ReferenceMaxLength = 60;
    public const int UserIdMaxLength = 450;

    private FeeReceipt()
    {
        // For EF Core.
        Number = string.Empty;
        CollectedBy = string.Empty;
    }

    public static FeeReceipt Create(
        int schoolId,
        int campusId,
        int feeInvoiceId,
        string number,
        decimal amount,
        PaymentMethod method,
        DateOnly receivedOn,
        string? reference,
        Guid idempotencyKey,
        string collectedBy)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(feeInvoiceId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        ArgumentException.ThrowIfNullOrWhiteSpace(collectedBy);
        if (idempotencyKey == Guid.Empty)
        {
            throw new ArgumentException("A receipt needs an idempotency key.", nameof(idempotencyKey));
        }

        return new FeeReceipt
        {
            SchoolId = schoolId,
            CampusId = campusId,
            FeeInvoiceId = feeInvoiceId,
            Number = number,
            Amount = amount,
            Method = method,
            ReceivedOn = receivedOn,
            Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
            IdempotencyKey = idempotencyKey,
            CollectedBy = collectedBy,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int FeeInvoiceId { get; private set; }

    /// <summary>Unique within the school, printed on the receipt: <c>RCP-{campus code}-{yyyyMM}-{sequence}</c> (EDP-69).</summary>
    public string Number { get; private set; }

    public decimal Amount { get; private set; }

    public PaymentMethod Method { get; private set; }

    public DateOnly ReceivedOn { get; private set; }

    /// <summary>The cheque number, transfer reference or wallet transaction id, when the method has one.</summary>
    public string? Reference { get; private set; }

    public Guid IdempotencyKey { get; private set; }

    /// <summary>The account that took the payment at the counter.</summary>
    public string CollectedBy { get; private set; }
}
