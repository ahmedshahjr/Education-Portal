using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.PostPayrollPostings;

/// <summary>
/// Posts the approved payroll runs to the general ledger (EDP-59). Each run becomes one balanced journal entry: debit
/// <c>5101 Salaries expense</c> for the basic pay, credit <c>1301 Staff loans receivable</c> for the loan instalments recovered
/// and <c>2110 Salaries payable</c> for the net pay. The entry and the posting's link are saved together, so a run is posted
/// once. A school without one of the accounts gets the posting marked failed with its reason, and it is retried later. It runs
/// from the ledger job as the master tenant (SEC-AUTHZ-13), so it needs no signed-in user.
/// </summary>
public record PostPayrollPostingsCommand
{
    /// <summary>The run's time: the entry date is its UTC date.</summary>
    public DateTimeOffset Now { get; init; }

    /// <summary>The most postings handled in one run.</summary>
    public int Limit { get; init; } = 200;
}

public record PostPayrollPostingsResult(int Posted, int Failed);

public class PostPayrollPostingsCommandHandler
{
    public const string SalariesExpenseCode = "5101";
    public const string StaffLoansCode = "1301";
    public const string SalariesPayableCode = "2110";
    public const string StatutoryPayableCode = "2120";

    private static readonly string[] Codes = [SalariesExpenseCode, StaffLoansCode, SalariesPayableCode, StatutoryPayableCode];

    private readonly IApplicationDbContext _context;

    public PostPayrollPostingsCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PostPayrollPostingsResult> Handle(PostPayrollPostingsCommand request, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Limit);

        var due = await _context.PayrollPostings
            .Include(p => p.Run)
            .Where(p => p.Status != PayrollPostingStatus.Posted)
            .OrderBy(p => p.Id)
            .Take(request.Limit)
            .ToListAsync(cancellationToken);
        if (due.Count == 0)
        {
            return new PostPayrollPostingsResult(0, 0);
        }

        var schoolIds = due.Select(p => p.SchoolId).Distinct().ToList();
        var accounts = await _context.LedgerAccounts
            .Where(a => schoolIds.Contains(a.SchoolId) && Codes.Contains(a.Code))
            .Select(a => new { a.SchoolId, a.Code, a.Id })
            .ToListAsync(cancellationToken);
        var byKey = accounts.ToDictionary(a => (a.SchoolId, a.Code), a => a.Id);

        var entryDate = DateOnly.FromDateTime(request.Now.UtcDateTime);
        var posted = 0;
        var failed = 0;

        foreach (var posting in due)
        {
            if (!byKey.TryGetValue((posting.SchoolId, SalariesExpenseCode), out var expenseId)
                || !byKey.TryGetValue((posting.SchoolId, StaffLoansCode), out var loansId)
                || !byKey.TryGetValue((posting.SchoolId, SalariesPayableCode), out var payableId))
            {
                posting.MarkFailed($"The chart of accounts has no {SalariesExpenseCode}, {StaffLoansCode} or {SalariesPayableCode} account");
                await _context.SaveChangesAsync(cancellationToken);
                failed++;
                continue;
            }

            // Zero lines are left out: a run with no loan deductions has no 1301 line. Debits and credits still balance.
            // Statutory deductions go to their own liability (2120); loan and unpaid-leave deductions stay on 1301.
            var lines = new List<(int LedgerAccountId, decimal Debit, decimal Credit)> { (expenseId, posting.Gross, 0m) };
            var otherDeductions = posting.Deductions - posting.StatutoryDeductions;
            if (otherDeductions > 0m)
            {
                lines.Add((loansId, 0m, otherDeductions));
            }

            if (posting.StatutoryDeductions > 0m)
            {
                if (!byKey.TryGetValue((posting.SchoolId, StatutoryPayableCode), out var statutoryId))
                {
                    posting.MarkFailed($"The chart of accounts has no {StatutoryPayableCode} account for statutory deductions");
                    await _context.SaveChangesAsync(cancellationToken);
                    failed++;
                    continue;
                }

                lines.Add((statutoryId, 0m, posting.StatutoryDeductions));
            }

            if (posting.Net > 0m)
            {
                lines.Add((payableId, 0m, posting.Net));
            }

            var number = await JournalRules.NextNumberAsync(_context, posting.SchoolId, VoucherType.Journal, entryDate.Year, cancellationToken);
            var entry = JournalEntry.Post(
                posting.SchoolId,
                posting.CampusId,
                VoucherType.Journal,
                number,
                entryDate,
                $"Payroll run {posting.Run.BillingMonth:yyyy-MM}",
                JournalSource.Payroll,
                lines);

            _context.JournalEntries.Add(entry);
            posting.MarkPosted(entry);
            await _context.SaveChangesAsync(cancellationToken);
            posted++;
        }

        return new PostPayrollPostingsResult(posted, failed);
    }
}
