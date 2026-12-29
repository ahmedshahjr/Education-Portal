using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Common;

/// <summary>
/// The invoice and receipt rows a parent sees for a child's fees (EDP-66). Both the list and the invoice detail use these, so
/// the two cannot drift apart. The caller passes the invoices already limited to the linked child, and the tenant filter still applies.
/// </summary>
internal static class ParentFeeProjections
{
    /// <summary>Invoices, newest first, with the student and campus as public ids.</summary>
    public static IQueryable<FeeInvoiceDto> Invoices(IQueryable<FeeInvoice> invoices, IApplicationDbContext context) =>
        (from i in invoices
         join p in context.UserDetails.AsNoTracking() on i.StudentUserDetailsId equals p.Id
         join c in context.Campuses.AsNoTracking() on i.CampusId equals c.Id
         orderby i.Created descending
         select new FeeInvoiceDto(
             i.PublicId,
             i.Number,
             p.PublicId,
             c.PublicId,
             i.AcademicYear,
             i.BillingPeriod,
             i.DueDate,
             i.Gross,
             i.Discount,
             i.Net,
             i.LateFine,
             i.Paid,
             i.Balance,
             i.Status,
             i.Tax,
             i.PreviousArrears,
             (from school in context.Schools
              join country in context.Countries on school.CountryId equals country.Id
              where school.Id == i.SchoolId
              select (int?)country.CurrencyDecimals).FirstOrDefault() ?? 2,
             null,
             null));

    /// <summary>
    /// Counter receipts of the given invoices, newest first. Reversed is true once an approver has reversed the receipt. A receipt
    /// public id narrows the rows before the projection, so one receipt can be read without filtering the projected DTO.
    /// </summary>
    public static IQueryable<FeeReceiptDto> Receipts(IQueryable<FeeInvoice> invoices, IApplicationDbContext context, Guid? receiptId = null)
    {
        var receipts = context.FeeReceipts.AsNoTracking();
        if (receiptId is { } publicId)
        {
            receipts = receipts.Where(r => r.PublicId == publicId);
        }

        return from i in invoices
        join r in receipts on i.Id equals r.FeeInvoiceId
        join c in context.Campuses.AsNoTracking() on r.CampusId equals c.Id
        orderby r.Created descending
        select new FeeReceiptDto(
            r.PublicId,
            r.Number,
            i.PublicId,
            i.Number,
            c.PublicId,
            r.Amount,
            r.Method,
            r.ReceivedOn,
            r.Reference,
            context.FeeReceiptReversals.Any(v => v.FeeReceiptId == r.Id));
    }
}
