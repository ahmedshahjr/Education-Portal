using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeStudentLedger;

/// <summary>
/// The fee ledger of one student (EDP-42 View Ledger): the student's invoices, receipts and reversals with the running balance,
/// for the campuses the user may see. Needs the Fees module with the View right. Opened from the aging report.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeStudentLedgerQuery
{
    public Guid StudentId { get; init; }
}

public class GetFeeStudentLedgerQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;

    public GetFeeStudentLedgerQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<FeeStudentLedgerDto> Handle(GetFeeStudentLedgerQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken);
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var studentNumber = await _context.UserDetails.AsNoTracking()
            .Where(u => u.Id == studentId)
            .Select(u => u.AdmissionNumber)
            .SingleAsync(cancellationToken);

        var invoicesQuery = _context.FeeInvoices.AsNoTracking()
            .Where(i => i.StudentUserDetailsId == studentId && i.Status != FeeInvoiceStatus.Voided);
        if (allowed is not null)
        {
            invoicesQuery = invoicesQuery.Where(i => allowed.Contains(i.CampusId));
        }

        var invoices = await invoicesQuery
            .Select(i => new { i.Id, i.Number, i.Net, i.BillingPeriod, i.Created })
            .ToListAsync(cancellationToken);
        var invoiceIds = invoices.Select(i => i.Id).ToList();
        var invoiceNumbers = invoices.ToDictionary(i => i.Id, i => i.Number);

        var receipts = invoiceIds.Count == 0
            ? []
            : await _context.FeeReceipts.AsNoTracking()
                .Where(r => invoiceIds.Contains(r.FeeInvoiceId))
                .Select(r => new { r.FeeInvoiceId, r.Number, r.Amount, r.ReceivedOn })
                .ToListAsync(cancellationToken);

        var reversals = invoiceIds.Count == 0
            ? []
            : await _context.FeeReceiptReversals.AsNoTracking()
                .Where(v => invoiceIds.Contains(v.FeeInvoiceId))
                .Select(v => new { v.FeeInvoiceId, v.Amount, v.Created })
                .ToListAsync(cancellationToken);

        var lines = new List<(DateOnly Date, string Kind, string Reference, decimal Debit, decimal Credit)>();
        lines.AddRange(invoices.Select(i => (InvoiceDate(i.BillingPeriod, i.Created), FeeLedgerKinds.Invoice, i.Number, i.Net, 0m)));
        lines.AddRange(receipts.Select(r => (r.ReceivedOn, FeeLedgerKinds.Receipt, r.Number, 0m, r.Amount)));
        lines.AddRange(reversals.Select(v => (DateOnly.FromDateTime(v.Created.UtcDateTime), FeeLedgerKinds.Reversal, invoiceNumbers[v.FeeInvoiceId], v.Amount, 0m)));

        var running = 0m;
        var entries = lines
            .OrderBy(l => l.Date)
            .ThenBy(l => l.Kind, StringComparer.Ordinal)
            .ThenBy(l => l.Reference, StringComparer.Ordinal)
            .Select(l =>
            {
                running += l.Debit - l.Credit;
                return new FeeLedgerEntryDto(l.Date, l.Kind, l.Reference, l.Debit, l.Credit, running);
            })
            .ToList();

        var (currencyCode, currencyDecimals) = await SchoolCurrency.FindAsync(_context, _tenant.SchoolId, cancellationToken);
        return new FeeStudentLedgerDto(request.StudentId, studentNumber, entries, running, currencyCode, currencyDecimals);
    }

    /// <summary>
    /// The first day of the billed month, or the day the invoice was raised when that is earlier. An invoice billed ahead of its
    /// month is dated when it was raised, so a payment taken against it never comes before it in the ledger.
    /// </summary>
    private static DateOnly InvoiceDate(string billingPeriod, DateTimeOffset created)
    {
        var periodStart = DateOnly.ParseExact(billingPeriod + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var raised = DateOnly.FromDateTime(created.UtcDateTime);
        return raised < periodStart ? raised : periodStart;
    }
}
