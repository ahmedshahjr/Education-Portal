using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Common;

/// <summary>
/// Posts the fine of a returned loan to the student's fees ledger (EDP-67, EDP-11). Used when the Fees module is on for the campus
/// and the school has a current academic year. Otherwise the fine stays to be paid at the library counter. Staff fines always
/// stay at the counter.
/// </summary>
public static class LibraryFinePosting
{
    public const string FeeHeadCode = "LIBFINE";
    public const string FeeHeadName = "Library fine";

    /// <summary>Returns true when the fine was posted to a fee invoice. The caller saves the context.</summary>
    public static async Task<bool> TryPostToFeesAsync(IApplicationDbContext context, IModuleAccess modules, LibraryLoan loan, DateOnly today, CancellationToken cancellationToken)
    {
        if (loan.FineAmount <= 0m || loan.BorrowerType != LibraryBorrowerType.Student || loan.FeeInvoiceId is not null || loan.FeeInvoice is not null)
        {
            return false;
        }

        if (!await modules.HasModuleAsync(loan.SchoolId, ModuleCode.Fees, loan.CampusId, cancellationToken))
        {
            return false;
        }

        var academicYear = await context.AcademicYears.Where(y => y.IsCurrent).Select(y => y.Name).FirstOrDefaultAsync(cancellationToken);
        if (academicYear is null)
        {
            return false;
        }

        var feeHead = await context.FeeHeads.FirstOrDefaultAsync(h => h.Code == FeeHeadCode, cancellationToken);
        if (feeHead is null)
        {
            feeHead = FeeHead.Create(loan.SchoolId, FeeHeadCode, FeeHeadName, FeeTaxClassification.Exempt);
            context.FeeHeads.Add(feeHead);

            // The fee head needs its id before the invoice line can refer to it.
            await context.SaveChangesAsync(cancellationToken);
        }

        var lines = new List<FeeInvoiceLine> { FeeInvoiceLine.Create(loan.SchoolId, 0, feeHead.Id, loan.FineAmount, 0m, 0m, 0m) };
        var number = $"LIB-{Guid.NewGuid():N}"[..FeeInvoice.NumberMaxLength].ToUpperInvariant();
        var invoice = FeeInvoice.Issue(loan.SchoolId, loan.CampusId, loan.BorrowerUserDetailsId, academicYear, today.ToString("yyyy-MM", CultureInfo.InvariantCulture), today, number, lines);
        context.FeeInvoices.Add(invoice);
        context.FeePostings.Add(FeePosting.Queue(invoice));
        loan.PostFineToFees(invoice);
        return true;
    }
}
