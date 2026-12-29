using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using EducationPortal.Infrastructure.Documents.Typesetting;
using Net.Codecrete.QrCodeGenerator;
using SkiaSharp;

namespace EducationPortal.Infrastructure.Documents.FeeInvoices;

/// <summary>
/// The portrait A4 invoice (EDP-41): the term invoice, the UAE Tax Invoice and the Saudi Simplified Tax Invoice with its ZATCA
/// QR code. A right-to-left language mirrors the columns.
/// </summary>
internal static class A4InvoiceLayout
{
    private const float QrSize = 110;
    private const float Size = 11;

    public static void Draw(ScriptPdfWriter writer, FeeInvoicePdfModel invoice, FeeInvoiceText text)
    {
        var context = invoice.Context;
        writer.WriteLine(invoice.SchoolName, 12, bold: true);
        writer.WriteLine(text.Label(TitleOf(context.Layout)), 18, bold: true);
        if (context.Layout == FeeInvoiceLayout.SaudiSimplifiedTaxInvoice)
        {
            var width = writer.Width - (2 * writer.Margin);
            writer.WriteCells([new ScriptCell("Simplified Tax Invoice", writer.Margin, width, text.RightToLeft)], Size);
        }

        foreach (var line in DetailsOf(invoice, text))
        {
            writer.WriteLine(line, Size);
        }

        writer.WriteLine(string.Empty, Size);
        writer.WriteCells(Row(writer, text, text.Label("FeeHead"), text.Label("Amount"), text.Label("Discount"), text.Label("Tax"), text.Label("Net")), Size, bold: true);
        foreach (var line in invoice.Lines)
        {
            writer.WriteCells(Row(writer, text, line.FeeHeadName, text.Money(line.Amount), text.Money(line.Discount), text.Money(line.Tax), text.Money(line.Net)), Size);
        }

        writer.WriteLine(string.Empty, Size);
        foreach (var (label, value) in TotalsOf(invoice))
        {
            writer.WriteCells(Total(writer, text, text.Label(label), text.Money(value)), Size, bold: label == "Balance");
        }

        DrawZatcaQr(writer, invoice, text);
    }

    private static string TitleOf(FeeInvoiceLayout layout) => layout switch
    {
        FeeInvoiceLayout.UaeTaxInvoice => "TaxInvoice",
        FeeInvoiceLayout.SaudiSimplifiedTaxInvoice => "SimplifiedTaxInvoice",
        _ => "TermInvoice",
    };

    private static IEnumerable<string> DetailsOf(FeeInvoicePdfModel invoice, FeeInvoiceText text)
    {
        var context = invoice.Context;
        yield return text.Field("InvoiceNumber", invoice.Number);
        yield return text.Field("IssueDate", FeeInvoiceText.Date(DateOnly.FromDateTime(context.IssuedAt.UtcDateTime)));
        yield return text.Field("DueDate", FeeInvoiceText.Date(invoice.DueDate));
        if (context.SellerTaxNumber is { } taxNumber)
        {
            yield return text.Field("TaxNumber", taxNumber);
        }

        yield return text.Field("Student", context.StudentName);
        yield return text.Field("AcademicYear", invoice.AcademicYear);
        yield return text.Field("BillingPeriod", invoice.BillingPeriod);
        yield return text.Field("Status", text.Label($"Status_{invoice.Status}"));
        if (context.CurrencyCode is { } currency)
        {
            yield return text.Field("Currency", currency);
        }
    }

    private static (string Label, decimal Value)[] TotalsOf(FeeInvoicePdfModel invoice) =>
    [
        ("Gross", invoice.Gross),
        ("Discount", invoice.Discount),
        ("Tax", invoice.Tax),
        ("Net", invoice.Net),
        ("LateFine", invoice.LateFine),
        ("Paid", invoice.Paid),
        ("Balance", invoice.Balance),
        ("Arrears", invoice.PreviousArrears),
    ];

    private static ScriptCell[] Row(ScriptPdfWriter writer, FeeInvoiceText text, string name, string amount, string discount, string tax, string net) =>
    [
        Cell(writer, text, name, 0, 195, alignEnd: false),
        Cell(writer, text, amount, 200, 70, alignEnd: true),
        Cell(writer, text, discount, 275, 70, alignEnd: true),
        Cell(writer, text, tax, 350, 70, alignEnd: true),
        Cell(writer, text, net, 425, 70, alignEnd: true),
    ];

    private static ScriptCell[] Total(ScriptPdfWriter writer, FeeInvoiceText text, string label, string value) =>
    [
        Cell(writer, text, label, 250, 170, alignEnd: false),
        Cell(writer, text, value, 425, 70, alignEnd: true),
    ];

    /// <summary>A cell measured from the side the language starts on, so right-to-left invoices mirror.</summary>
    private static ScriptCell Cell(ScriptPdfWriter writer, FeeInvoiceText text, string value, float start, float width, bool alignEnd)
    {
        var left = text.RightToLeft ? writer.Width - writer.Margin - start - width : writer.Margin + start;
        return new ScriptCell(value, left, width, AlignRight: alignEnd != text.RightToLeft);
    }

    /// <summary>ZATCA needs the seller's VAT number in the code, so a school without one prints no code.</summary>
    private static void DrawZatcaQr(ScriptPdfWriter writer, FeeInvoicePdfModel invoice, FeeInvoiceText text)
    {
        var context = invoice.Context;
        if (context.Layout != FeeInvoiceLayout.SaudiSimplifiedTaxInvoice || context.SellerTaxNumber is not { } vatNumber)
        {
            return;
        }

        var payload = ZatcaQrPayload.Encode(invoice.SchoolName, vatNumber, context.IssuedAt, invoice.Net, invoice.Tax);
        var png = QrCode.EncodeText(payload, QrCode.Ecc.Medium).ToPngBitmap(4, 4, 0x000000, 0xFFFFFF);
        var left = text.RightToLeft ? writer.Width - writer.Margin - QrSize : writer.Margin;
        var top = writer.Height - writer.Margin - QrSize;
        writer.DrawImage(png, new SKRect(left, top, left + QrSize, top + QrSize));
    }
}
