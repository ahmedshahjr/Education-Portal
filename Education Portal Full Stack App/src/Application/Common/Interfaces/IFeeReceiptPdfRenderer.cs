using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>What a counter receipt prints: the school, the numbers, the amount, the method and whether it was reversed (EDP-66).</summary>
public sealed record FeeReceiptPdfModel(
    string SchoolName,
    string ReceiptNumber,
    string InvoiceNumber,
    string CurrencyCode,
    decimal Amount,
    PaymentMethod Method,
    DateOnly ReceivedOn,
    string? Reference,
    bool Reversed);

/// <summary>Turns a counter receipt into a PDF document (EDP-66). Implemented in Infrastructure.</summary>
public interface IFeeReceiptPdfRenderer
{
    byte[] Render(FeeReceiptPdfModel receipt);
}
