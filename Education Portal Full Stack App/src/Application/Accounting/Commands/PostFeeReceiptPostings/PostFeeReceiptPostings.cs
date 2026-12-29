using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Commands.PostFeeReceiptPostings;

/// <summary>
/// Posts the queued counter receipts to the general ledger (EDP-42). Each receipt becomes one balanced journal entry: debit
/// <c>1101 Cash</c>, credit <c>1201 Student fees receivable</c>, for the receipt's amount on its campus. The entry and the
/// posting's link are saved together, so a retry never posts twice. A posting whose school has no such account is marked failed
/// with its reason and retried later. It runs from the fee posting job as the master tenant (SEC-AUTHZ-13).
/// </summary>
public record PostFeeReceiptPostingsCommand
{
    /// <summary>The run's time: the entry date is its UTC date.</summary>
    public DateTimeOffset Now { get; init; }

    /// <summary>The most postings handled in one run.</summary>
    public int Limit { get; init; } = 200;

    /// <summary>Only these postings, when the caller retries known ones (EDP-46); every unposted one when left out.</summary>
    public IReadOnlyCollection<int>? PostingIds { get; init; }
}

public record PostFeeReceiptPostingsResult(int Posted, int Failed);

public class PostFeeReceiptPostingsCommandHandler
{
    public const string CashCode = "1101";
    public const string ReceivableCode = "1201";

    private readonly IApplicationDbContext _context;

    public PostFeeReceiptPostingsCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PostFeeReceiptPostingsResult> Handle(PostFeeReceiptPostingsCommand request, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Limit);

        var entryDate = DateOnly.FromDateTime(request.Now.UtcDateTime);
        // A campus whose voucher period is closed keeps its postings queued until it opens again.
        var closed = await VoucherPeriodLocks.ClosedCampusIdsAsync(_context, entryDate, request.Now, cancellationToken);

        var due = await _context.FeeReceiptPostings
            .Include(p => p.Receipt)
            .Where(p => p.Status != FeePostingStatus.Posted && !closed.Contains(p.CampusId))
            .Where(p => request.PostingIds == null
                ? p.Attempts < PostingRetryPolicy.MaxAutomaticAttempts
                : request.PostingIds.Contains(p.Id))
            .OrderBy(p => p.Id)
            .Take(request.Limit)
            .ToListAsync(cancellationToken);
        if (due.Count == 0)
        {
            return new PostFeeReceiptPostingsResult(0, 0);
        }

        var schoolIds = due.Select(p => p.SchoolId).Distinct().ToList();
        var accounts = await _context.LedgerAccounts
            .Where(a => schoolIds.Contains(a.SchoolId) && (a.Code == CashCode || a.Code == ReceivableCode))
            .Select(a => new { a.SchoolId, a.Code, a.Id })
            .ToListAsync(cancellationToken);
        var byKey = accounts.ToDictionary(a => (a.SchoolId, a.Code), a => a.Id);

        var posted = 0;
        var failed = 0;

        foreach (var posting in due)
        {
            if (!byKey.TryGetValue((posting.SchoolId, CashCode), out var cashId)
                || !byKey.TryGetValue((posting.SchoolId, ReceivableCode), out var receivableId))
            {
                posting.MarkFailed($"The chart of accounts has no {CashCode} or {ReceivableCode} account");
                await _context.SaveChangesAsync(cancellationToken);
                failed++;
                continue;
            }

            var number = await JournalRules.NextNumberAsync(_context, posting.SchoolId, VoucherType.CashReceipt, entryDate.Year, cancellationToken);
            var entry = JournalEntry.Post(
                posting.SchoolId,
                posting.CampusId,
                VoucherType.CashReceipt,
                number,
                entryDate,
                $"Fee receipt {posting.Receipt.Number}",
                JournalSource.Fees,
                [(cashId, posting.Amount, 0m), (receivableId, 0m, posting.Amount)]);

            _context.JournalEntries.Add(entry);
            posting.MarkPosted(entry);
            await _context.SaveChangesAsync(cancellationToken);
            posted++;
        }

        return new PostFeeReceiptPostingsResult(posted, failed);
    }
}
