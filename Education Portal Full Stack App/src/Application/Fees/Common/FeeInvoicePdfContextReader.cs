using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>Reads who and where an invoice is for, so it can be printed in its country's layout and language (EDP-41).</summary>
internal static class FeeInvoicePdfContextReader
{
    public static async Task<FeeInvoicePdfContext> ReadAsync(IApplicationDbContext context, FeeInvoice invoice, CancellationToken cancellationToken)
    {
        var taxNumber = await context.Schools.AsNoTracking()
            .Where(s => s.Id == invoice.SchoolId)
            .Select(s => s.TaxNumber)
            .SingleAsync(cancellationToken);
        var studentName = await context.UserDetails.AsNoTracking()
            .Where(p => p.Id == invoice.StudentUserDetailsId)
            .Select(p => p.FirstName + " " + p.LastName)
            .SingleAsync(cancellationToken);
        var language = await GuardianNoticeMessage.SchoolLanguageAsync(context, invoice.SchoolId, cancellationToken);
        var currency = await SchoolCurrency.FindAsync(context, invoice.SchoolId, cancellationToken);

        return new FeeInvoicePdfContext(
            FeeInvoiceLayouts.For(invoice.CountryPackCode),
            language ?? "en",
            studentName,
            taxNumber,
            invoice.Created,
            currency.CurrencyCode,
            currency.CurrencyDecimals);
    }
}
