using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using EducationPortal.Infrastructure.Documents.FeeInvoices;
using EducationPortal.Infrastructure.Documents.Typesetting;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Writes fee invoices as PDFs, each in its country's layout (EDP-41). An invoice holds a student's fee data, so nothing it
/// draws is logged here.
/// </summary>
public sealed class FeeInvoiceRenderer : IFeeInvoicePdfRenderer
{
    private const float ChallanMargin = 28;

    public byte[] Render(FeeInvoicePdfModel invoice) => RenderMany([invoice]);

    /// <summary>
    /// One PDF with one page per invoice, in the order given (EDP-41 batch PDF). The page size follows the first invoice: a batch
    /// is one school's, so its invoices share a layout unless the school changed country pack within the billing period.
    /// </summary>
    public byte[] RenderMany(IReadOnlyList<FeeInvoicePdfModel> invoices)
    {
        var title = invoices.Count == 1 ? invoices[0].Number : "Fee invoices";
        var challan = invoices.Count > 0 && invoices[0].Context.Layout == FeeInvoiceLayout.PakistanBankChallan;
        var (width, height, margin) = challan
            ? (ScriptPdfDocument.A4Height, ScriptPdfDocument.A4Width, ChallanMargin)
            : (ScriptPdfDocument.A4Width, ScriptPdfDocument.A4Height, ScriptPdfDocument.DefaultMargin);

        return ScriptPdfDocument.Build(width, height, margin, title, writer =>
        {
            for (var index = 0; index < invoices.Count; index++)
            {
                if (index > 0)
                {
                    writer.NewPage();
                }

                var text = new FeeInvoiceText(invoices[index].Context);
                if (challan)
                {
                    BankChallanLayout.Draw(writer, invoices[index], text);
                }
                else
                {
                    A4InvoiceLayout.Draw(writer, invoices[index], text);
                }
            }
        });
    }
}
