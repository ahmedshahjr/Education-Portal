using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Commands.PostFeePostings;

/// <summary>
/// Posts the queued fee receivables to the general ledger (EDP-46). Each invoice becomes one balanced journal entry:
/// debit <c>1201 Student fees receivable</c> for the invoice's net amount, credit <c>4101 Tuition fee income</c> and, for the
/// tax part, <c>2105 VAT / output tax payable</c>, on its campus. The entry and the posting's link are saved together, so a retry never posts twice. A posting whose school has no
/// such account is marked failed with its reason and retried later. It runs from the fee posting job as the master tenant
/// (SEC-AUTHZ-13), so it does not need a signed-in user.
/// </summary>
public record PostFeePostingsCommand
{
    /// <summary>The run's time: the entry date is its UTC date.</summary>
    public DateTimeOffset Now { get; init; }

    /// <summary>The most postings handled in one run.</summary>
    public int Limit { get; init; } = 200;

    /// <summary>Only these postings, when the caller retries known ones (EDP-46); every unposted one when left out.</summary>
    public IReadOnlyCollection<int>? PostingIds { get; init; }
}

public record PostFeePostingsResult(int Posted, int Failed);

public class PostFeePostingsCommandHandler
{
    public const string ReceivableCode = "1201";
    public const string IncomeCode = "4101";
    public const string TaxPayableCode = "2105";

    private readonly IApplicationDbContext _context;

    public PostFeePostingsCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PostFeePostingsResult> Handle(PostFeePostingsCommand request, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Limit);

        var entryDate = DateOnly.FromDateTime(request.Now.UtcDateTime);
        // A campus whose voucher period is closed keeps its postings queued until it opens again.
        var closed = await VoucherPeriodLocks.ClosedCampusIdsAsync(_context, entryDate, request.Now, cancellationToken);

        var due = await _context.FeePostings
            .Include(p => p.Invoice)
            .Where(p => p.Status != FeePostingStatus.Posted && !closed.Contains(p.CampusId))
            .Where(p => request.PostingIds == null
                ? p.Attempts < PostingRetryPolicy.MaxAutomaticAttempts
                : request.PostingIds.Contains(p.Id))
            .OrderBy(p => p.Id)
            .Take(request.Limit)
            .ToListAsync(cancellationToken);
        if (due.Count == 0)
        {
            return new PostFeePostingsResult(0, 0);
        }

        var schoolIds = due.Select(p => p.SchoolId).Distinct().ToList();
        var accounts = await _context.LedgerAccounts
            .Where(a => schoolIds.Contains(a.SchoolId) && (a.Code == ReceivableCode || a.Code == IncomeCode || a.Code == TaxPayableCode || a.Code == FeeCreditAccount.OpeningBalanceEquityCode))
            .Select(a => new { a.SchoolId, a.Code, a.Id })
            .ToListAsync(cancellationToken);
        var byKey = accounts.ToDictionary(a => (a.SchoolId, a.Code), a => a.Id);

        var posted = 0;
        var failed = 0;

        foreach (var posting in due)
        {
            if (posting.Amount == 0m)
            {
                // A zero invoice has nothing to post; it is closed so it is not picked up again.
                posting.MarkPosted(null);
                await _context.SaveChangesAsync(cancellationToken);
                posted++;
                continue;
            }

            var creditCode = FeeCreditAccount.CodeFor(posting.Invoice);
            if (!byKey.TryGetValue((posting.SchoolId, ReceivableCode), out var receivableId)
                || !byKey.TryGetValue((posting.SchoolId, creditCode), out var incomeId))
            {
                posting.MarkFailed($"The chart of accounts has no {ReceivableCode} or {creditCode} account");
                await _context.SaveChangesAsync(cancellationToken);
                failed++;
                continue;
            }

            var taxPayableId = byKey.TryGetValue((posting.SchoolId, TaxPayableCode), out var accountId) ? accountId : (int?)null;
            if (posting.TaxAmount != 0m && taxPayableId is null)
            {
                posting.MarkFailed($"The chart of accounts has no {TaxPayableCode} account");
                await _context.SaveChangesAsync(cancellationToken);
                failed++;
                continue;
            }

            var number = await JournalRules.NextNumberAsync(_context, posting.SchoolId, VoucherType.Journal, entryDate.Year, cancellationToken);
            var entry = JournalEntry.Post(
                posting.SchoolId,
                posting.CampusId,
                VoucherType.Journal,
                number,
                entryDate,
                $"Fee invoice {posting.Invoice.Number}",
                JournalSource.Fees,
                FeeReceivableLines.Issue(receivableId, incomeId, taxPayableId, posting.Amount, posting.TaxAmount));

            _context.JournalEntries.Add(entry);
            posting.MarkPosted(entry);
            await _context.SaveChangesAsync(cancellationToken);
            posted++;
        }

        return new PostFeePostingsResult(posted, failed);
    }
}
