using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>What a student already owed when the school joined the portal.</summary>
public sealed record OpeningArrear(int StudentUserDetailsId, decimal Amount);

/// <summary>
/// Turns opening arrears into fee invoices (EDP-42, T-006.5), so the counter, the aging report, the ledger and the leaving
/// check treat them like any other debt. Each is dated to the month before, so the next bill shows it as earlier arrears,
/// carries no tax and no late fine, and is queued for the ledger. The caller saves the context.
/// </summary>
public class OpeningArrearsIssuer
{
    public const string FeeHeadCode = "OPENBAL";
    public const string FeeHeadName = "Opening arrears";

    private readonly IApplicationDbContext _context;

    public OpeningArrearsIssuer(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task IssueAsync(int schoolId, int campusId, IReadOnlyCollection<OpeningArrear> arrears, DateOnly today, CancellationToken cancellationToken)
    {
        if (arrears.Count == 0)
        {
            return;
        }

        var feeHeadId = await EnsureFeeHeadAsync(schoolId, cancellationToken);
        var dueDate = new DateOnly(today.Year, today.Month, 1).AddDays(-1);
        var period = dueDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);

        foreach (var arrear in arrears)
        {
            var lines = new List<FeeInvoiceLine> { FeeInvoiceLine.Create(schoolId, 0, feeHeadId, arrear.Amount, 0m, 0m, 0m) };
            var number = $"OPB-{Guid.NewGuid():N}"[..FeeInvoice.NumberMaxLength].ToUpperInvariant();
            var invoice = FeeInvoice.Issue(schoolId, campusId, arrear.StudentUserDetailsId, FeeInvoice.OpeningBalanceYear, period, dueDate, number, lines);
            _context.FeeInvoices.Add(invoice);
            _context.FeePostings.Add(FeePosting.Queue(invoice));
        }
    }

    private async Task<int> EnsureFeeHeadAsync(int schoolId, CancellationToken cancellationToken)
    {
        var feeHead = await _context.FeeHeads.FirstOrDefaultAsync(h => h.Code == FeeHeadCode, cancellationToken);
        if (feeHead is null)
        {
            feeHead = FeeHead.Create(schoolId, FeeHeadCode, FeeHeadName, FeeTaxClassification.Exempt);
            _context.FeeHeads.Add(feeHead);

            // The fee head needs its id before the invoice lines can refer to it.
            await _context.SaveChangesAsync(cancellationToken);
        }

        return feeHead.Id;
    }
}
