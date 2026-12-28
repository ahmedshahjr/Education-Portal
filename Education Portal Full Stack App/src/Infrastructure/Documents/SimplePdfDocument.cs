using System.Globalization;
using System.Text;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Writes a one-page A4 PDF with the standard Helvetica fonts, which need no embedded font file, so the documents add no package
/// to the build (the PDF libraries that exist are AGPL, commercial-licensed, or carry known advisories). The text is WinAnsi:
/// characters outside Latin-1 are written as "?". Shared by the staff documents (No-Dues certificate, payslip).
/// </summary>
internal static class SimplePdfDocument
{
    private const int PageWidth = 595;
    private const int PageHeight = 842;
    private const int Left = 60;
    private const int Top = 780;

    /// <summary>Lays the lines out from the top of the page, one after another, and returns the PDF bytes.</summary>
    internal static byte[] Build(IReadOnlyList<(string Text, bool Bold, int Size)> lines, string title)
    {
        var content = new StringBuilder();
        var y = Top;
        foreach (var (text, bold, size) in lines)
        {
            if (text.Length > 0)
            {
                content.Append("BT /").Append(bold ? "F2" : "F1").Append(' ').Append(size).Append(" Tf ")
                    .Append(Left).Append(' ').Append(y).Append(" Td (").Append(Escape(text)).Append(") Tj ET\n");
            }
            y -= size + 10;
        }
        var stream = content.ToString();

        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth} {PageHeight}] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>",
            $"<< /Length {stream.Length} >>\nstream\n{stream}endstream",
            $"<< /Title ({Escape(title)}) /Producer (EducationPortal) >>",
        };

        var output = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(output.Length);
            output.Append(index + 1).Append(" 0 obj\n").Append(objects[index]).Append("\nendobj\n");
        }
        var xref = output.Length;
        output.Append("xref\n0 ").Append(objects.Count + 1).Append('\n');
        output.Append("0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            output.Append(offset.ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        }
        output.Append("trailer\n<< /Size ").Append(objects.Count + 1).Append(" /Root 1 0 R /Info 7 0 R >>\n");
        output.Append("startxref\n").Append(xref).Append("\n%%EOF\n");
        return Encoding.ASCII.GetBytes(output.ToString());
    }

    /// <summary>Escapes the PDF string delimiters and replaces characters that WinAnsi cannot show.</summary>
    internal static string Escape(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (character is '(' or ')' or '\\')
            {
                builder.Append('\\').Append(character);
            }
            else if (character is < ' ' or > '~')
            {
                builder.Append('?');
            }
            else
            {
                builder.Append(character);
            }
        }
        return builder.ToString();
    }
}
