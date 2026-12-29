using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Common;

/// <summary>A counter receipt as the receipts list shows it. Reversed is true once an approver has reversed it.</summary>
public record FeeReceiptDto(
    Guid Id,
    string Number,
    Guid InvoiceId,
    string InvoiceNumber,
    Guid CampusId,
    decimal Amount,
    PaymentMethod Method,
    DateOnly ReceivedOn,
    string? Reference,
    bool Reversed,
    string? StudentName = null,
    string? CollectedBy = null,
    string? Section = null);
