using System.Globalization;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using static EducationPortal.Infrastructure.Documents.FeePdfLayout;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws a financial statement as an A4 PDF with PdfSharpCore (MIT, the same library as the fee documents, EDP-47): the heading, the
/// period, the account rows and the totals. Long statements continue on the next page.
/// </summary>
public sealed class PdfSharpFinancialStatementRenderer : IFinancialStatementPdfRenderer
{
    private const double Bottom = 790;
    private const double CodeX = Left;
    private const double NameX = Left + 60;
    private const double DebitX = Left + 230;
    private const double CreditX = Left + 300;
    private const double BalanceX = Left + 370;
    private const double LastYearX = Left + 440;
    private const double ColumnWidth = 65;
    private const double NameWidth = 165;
    private const double TierIndent = 6;

    public byte[] Render(FinancialStatementDto statement)
    {
        using var document = new PdfDocument();
        document.Info.Title = HeadingOf(statement.Kind);
        var page = NewPage(document);
        var gfx = XGraphics.FromPdfPage(page);
        var y = DrawHeader(gfx, HeadingOf(statement.Kind), $"{statement.From:yyyy-MM-dd} to {statement.To:yyyy-MM-dd}");
        y = DrawColumnTitles(gfx, y);

        foreach (var row in statement.Rows)
        {
            if (y > Bottom)
            {
                gfx.Dispose();
                page = NewPage(document);
                gfx = XGraphics.FromPdfPage(page);
                y = DrawColumnTitles(gfx, 50);
            }

            var font = row.IsGroup ? Bold : Body;
            var indent = (row.Tier - 1) * TierIndent;
            gfx.DrawString(row.Code, font, XBrushes.Black, new XRect(CodeX, y, 55, 16), XStringFormats.TopLeft);
            gfx.DrawString(row.Name, font, XBrushes.Black, new XRect(NameX + indent, y, NameWidth - indent, 16), XStringFormats.TopLeft);
            DrawMoney(gfx, y, row.Debit, DebitX, font);
            DrawMoney(gfx, y, row.Credit, CreditX, font);
            DrawMoney(gfx, y, row.Balance, BalanceX, font);
            DrawMoney(gfx, y, row.ComparativeBalance, LastYearX, font);
            y += 16;
        }

        if (y > Bottom)
        {
            gfx.Dispose();
            page = NewPage(document);
            gfx = XGraphics.FromPdfPage(page);
            y = 50;
        }

        y += 8;
        gfx.DrawString("Total", Bold, XBrushes.Black, new XRect(NameX, y, NameWidth, 16), XStringFormats.TopLeft);
        DrawMoney(gfx, y, statement.TotalDebit, DebitX, Bold);
        DrawMoney(gfx, y, statement.TotalCredit, CreditX, Bold);
        y += 24;
        foreach (var (label, value) in SummaryLines(statement))
        {
            gfx.DrawString($"{label}: {value}", Body, XBrushes.Black, new XRect(Left, y, Width, 16), XStringFormats.TopLeft);
            y += 16;
        }

        gfx.Dispose();
        return Save(document);
    }

    private static double DrawColumnTitles(XGraphics gfx, double y)
    {
        gfx.DrawString("Code", Bold, XBrushes.Black, new XRect(CodeX, y, 55, 16), XStringFormats.TopLeft);
        gfx.DrawString("Account", Bold, XBrushes.Black, new XRect(NameX, y, NameWidth, 16), XStringFormats.TopLeft);
        gfx.DrawString("Debit", Bold, XBrushes.Black, new XRect(DebitX, y, ColumnWidth, 16), XStringFormats.TopRight);
        gfx.DrawString("Credit", Bold, XBrushes.Black, new XRect(CreditX, y, ColumnWidth, 16), XStringFormats.TopRight);
        gfx.DrawString("Balance", Bold, XBrushes.Black, new XRect(BalanceX, y, ColumnWidth, 16), XStringFormats.TopRight);
        gfx.DrawString("Last year", Bold, XBrushes.Black, new XRect(LastYearX, y, ColumnWidth, 16), XStringFormats.TopRight);
        return y + 20;
    }

    private static void DrawMoney(XGraphics gfx, double y, decimal value, double x, XFont? font = null) =>
        gfx.DrawString(Money(value), font ?? Body, XBrushes.Black, new XRect(x, y, ColumnWidth, 16), XStringFormats.TopRight);

    private static IEnumerable<(string Label, string Value)> SummaryLines(FinancialStatementDto statement)
    {
        if (statement.NetProfit is { } profit)
        {
            yield return ("Net profit", Money(profit));
        }

        if (statement.TotalAssets is { } assets)
        {
            yield return ("Total assets", Money(assets));
        }

        if (statement.TotalLiabilitiesAndEquity is { } liabilities)
        {
            yield return ("Liabilities and equity", Money(liabilities));
        }

        if (statement.Balanced is { } balanced)
        {
            yield return ("Balanced", balanced ? "yes" : "no");
        }
    }

    private static string HeadingOf(FinancialStatementKind kind) => kind switch
    {
        FinancialStatementKind.TrialBalance => "Trial balance",
        FinancialStatementKind.ProfitAndLoss => "Profit and loss",
        _ => "Balance sheet",
    };
}
