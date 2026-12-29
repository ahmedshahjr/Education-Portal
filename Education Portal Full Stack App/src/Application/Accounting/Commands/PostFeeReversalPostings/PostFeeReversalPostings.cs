using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Commands.PostFeeReversalPostings;

/// <summary>
/// Reverses the ledger entry of a reversed counter receipt (EDP-42, EDP-46). Due is every reversal whose cash receipt entry is
/// still posted: it gets a journal entry with the debits and credits swapped, and is marked reversed in the same save, so a
/// repeated run does nothing. A receipt not posted yet is reversed in the run that posts it. It runs from the fee posting job
/// as the master tenant (SEC-AUTHZ-13).
/// </summary>
public record PostFeeReversalPostingsCommand
{
    /// <summary>The run's time: the entry date is its UTC date.</summary>
    public DateTimeOffset Now { get; init; }

    /// <summary>The most reversals handled in one run.</summary>
    public int Limit { get; init; } = 200;
}

public class PostFeeReversalPostingsCommandHandler
{
    private readonly IApplicationDbContext _context;

    public PostFeeReversalPostingsCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Returns how many entries were reversed.</summary>
    public async Task<int> Handle(PostFeeReversalPostingsCommand request, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Limit);

        var entryDate = DateOnly.FromDateTime(request.Now.UtcDateTime);
        var closed = await VoucherPeriodLocks.ClosedCampusIdsAsync(_context, entryDate, request.Now, cancellationToken);

        var due = await (
            from reversal in _context.FeeReceiptReversals.AsNoTracking()
            join posting in _context.FeeReceiptPostings.AsNoTracking() on reversal.FeeReceiptId equals posting.FeeReceiptId
            join entry in _context.JournalEntries.AsNoTracking() on posting.JournalEntryId equals entry.Id
            where entry.Status == JournalStatus.Posted && !closed.Contains(entry.CampusId)
            orderby reversal.Id
            select new { EntryId = entry.Id, reversal.Reason })
            .Take(request.Limit)
            .ToListAsync(cancellationToken);

        foreach (var item in due)
        {
            var original = await _context.JournalEntries.Include(e => e.Lines).SingleAsync(e => e.Id == item.EntryId, cancellationToken);
            var number = await JournalRules.NextNumberAsync(_context, original.SchoolId, VoucherType.Journal, entryDate.Year, cancellationToken);
            original.MarkReversed();
            _context.JournalEntries.Add(JournalEntry.Post(
                original.SchoolId,
                original.CampusId,
                VoucherType.Journal,
                number,
                entryDate,
                $"Reversal of {original.Number}",
                JournalSource.Fees,
                original.Lines.Select(l => (l.LedgerAccountId, l.Credit, l.Debit)).ToList(),
                reversesId: original.Id,
                reversalReason: item.Reason));
            await _context.SaveChangesAsync(cancellationToken);
        }

        return due.Count;
    }
}
