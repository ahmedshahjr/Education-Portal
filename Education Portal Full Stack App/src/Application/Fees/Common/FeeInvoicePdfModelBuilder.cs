using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>Builds the printable model of one fee invoice, shared by the accountant's and the parent's PDF (EDP-41, EDP-66).</summary>
internal static class FeeInvoicePdfModelBuilder
{
    public static async Task<FeeInvoicePdfModel> BuildAsync(IApplicationDbContext context, FeeInvoice invoice, CancellationToken cancellationToken)
    {
        var schoolName = await context.Schools.AsNoTracking().Where(s => s.Id == invoice.SchoolId).Select(s => s.Name).SingleAsync(cancellationToken);
        var invoiceLines = await context.FeeInvoiceLines.AsNoTracking().Where(l => l.InvoiceId == invoice.Id).ToListAsync(cancellationToken);
        var headIds = invoiceLines.Select(l => l.FeeHeadId).Distinct().ToList();
        var headNames = await context.FeeHeads.AsNoTracking()
            .Where(h => headIds.Contains(h.Id))
            .ToDictionaryAsync(h => h.Id, h => h.Name, cancellationToken);
        var lines = invoiceLines
            .OrderBy(l => headNames[l.FeeHeadId], StringComparer.Ordinal)
            .Select(l => new FeeInvoicePdfLine(headNames[l.FeeHeadId], l.Amount, l.Discount, l.Net, l.Tax))
            .ToList();

        return new FeeInvoicePdfModel(
            schoolName,
            invoice.Number,
            invoice.AcademicYear,
            invoice.BillingPeriod,
            invoice.DueDate,
            invoice.Gross,
            invoice.Discount,
            invoice.Net,
            invoice.LateFine,
            invoice.Paid,
            invoice.Balance,
            invoice.Status,
            lines,
            invoice.Tax,
            invoice.PreviousArrears,
            await FeeInvoicePdfContextReader.ReadAsync(context, invoice, cancellationToken));
    }
}
