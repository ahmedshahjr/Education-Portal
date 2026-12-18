using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>Turns a fee invoice into a PDF document (EDP-41). Implemented in Infrastructure.</summary>
public interface IFeeInvoicePdfRenderer
{
    byte[] Render(FeeInvoicePdfModel invoice);
}
