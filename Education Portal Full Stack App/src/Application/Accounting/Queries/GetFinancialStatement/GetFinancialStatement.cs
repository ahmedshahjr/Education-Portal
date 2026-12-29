using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Queries.GetFinancialStatement;

/// <summary>
/// The trial balance, profit and loss, or balance sheet built from posted journal lines (EDP-47). Without a campus the
/// statement covers every campus the user may view (the consolidated view). Needs the Accounting module and the view right.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.View)]
public record GetFinancialStatementQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus, or every campus the user may view when left out.</summary>
    public Guid? CampusId { get; init; }

    public FinancialStatementKind Kind { get; init; }

    /// <summary>The first day of the period. The balance sheet ignores it and reads everything up to To.</summary>
    public DateOnly From { get; init; }

    /// <summary>The last day of the period, inclusive.</summary>
    public DateOnly To { get; init; }
}

public class GetFinancialStatementQueryValidator : AbstractValidator<GetFinancialStatementQuery>
{
    public GetFinancialStatementQueryValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        this.RequirePeriod(x => x.From, x => x.To);
    }
}

public class GetFinancialStatementQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;

    public GetFinancialStatementQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<FinancialStatementDto> Handle(GetFinancialStatementQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Accounting, AccessRight.View, cancellationToken);
        var campusId = await LedgerScope.ResolveCampusAsync(_context, schoolId, request.CampusId, cancellationToken);

        var posted = LedgerScope.PostedEntries(_context, schoolId, allowed, campusId);
        var sums = await SumAsync(posted, schoolId, request.Kind, request.From, request.To, cancellationToken);
        var earlier = await SumAsync(posted, schoolId, request.Kind, request.From.AddYears(-1), request.To.AddYears(-1), cancellationToken);

        var accounts = await _context.LedgerAccounts
            .AsNoTracking()
            .Where(a => a.SchoolId == schoolId)
            .Select(a => new StatementAccount(a.Id, a.ParentId, a.PublicId, a.Code, a.Name, a.Type, a.Tier))
            .ToListAsync(cancellationToken);

        var all = accounts
            .Where(a => sums.ContainsKey(a.Id) || earlier.ContainsKey(a.Id))
            .OrderBy(a => a.Code)
            .Select(a =>
            {
                var (debit, credit) = sums.GetValueOrDefault(a.Id);
                var (earlierDebit, earlierCredit) = earlier.GetValueOrDefault(a.Id);
                return new FinancialStatementRowDto(a.PublicId, a.Code, a.Name, a.Type, a.Tier, debit, credit, Natural(a.Type, debit, credit), Natural(a.Type, earlierDebit, earlierCredit), IsGroup: false);
            })
            .ToList();
        var rows = all.Where(r => Includes(request.Kind, r.Type)).ToList();

        var statement = Build(request, rows, all);
        return statement with { Rows = StatementTree.Arrange(accounts, rows.ToDictionary(r => r.AccountId)) };
    }

    /// <summary>The debits and credits of each account for one period. The balance sheet reads everything up to its last day.</summary>
    private async Task<Dictionary<int, (decimal Debit, decimal Credit)>> SumAsync(
        IQueryable<JournalEntry> posted,
        int schoolId,
        FinancialStatementKind kind,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var entries = kind == FinancialStatementKind.BalanceSheet
            ? posted.Where(e => e.EntryDate <= to)
            : posted.Where(e => e.EntryDate >= from && e.EntryDate <= to);

        var sums = await (from l in _context.JournalLines.AsNoTracking()
                          join e in entries on l.JournalEntryId equals e.Id
                          where l.SchoolId == schoolId
                          group l by l.LedgerAccountId into g
                          select new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
            .ToListAsync(cancellationToken);
        return sums.ToDictionary(x => x.AccountId, x => (x.Debit, x.Credit));
    }

    /// <summary>The account types a statement shows: all with activity for the trial balance, income and expense for the P&amp;L, the balance sheet types otherwise.</summary>
    private static bool Includes(FinancialStatementKind kind, AccountType type) => kind switch
    {
        FinancialStatementKind.TrialBalance => true,
        FinancialStatementKind.ProfitAndLoss => type is AccountType.Income or AccountType.Expense,
        _ => type is AccountType.Asset or AccountType.Liability or AccountType.Equity,
    };

    private static FinancialStatementDto Build(GetFinancialStatementQuery request, IReadOnlyList<FinancialStatementRowDto> rows, IReadOnlyList<FinancialStatementRowDto> all)
    {
        var debit = rows.Sum(r => r.Debit);
        var credit = rows.Sum(r => r.Credit);

        return request.Kind switch
        {
            FinancialStatementKind.ProfitAndLoss => new FinancialStatementDto(
                request.Kind, request.From, request.To, rows, debit, credit,
                NetProfit: rows.Where(r => r.Type == AccountType.Income).Sum(r => r.Balance) - rows.Where(r => r.Type == AccountType.Expense).Sum(r => r.Balance),
                TotalAssets: null, TotalLiabilitiesAndEquity: null, Balanced: null),

            FinancialStatementKind.BalanceSheet => BalanceSheet(request, rows, all),

            _ => new FinancialStatementDto(
                request.Kind, request.From, request.To, rows, debit, credit,
                NetProfit: null, TotalAssets: null, TotalLiabilitiesAndEquity: null, Balanced: debit == credit),
        };
    }

    /// <summary>Profit for the period up to the date is added to equity, since the year is not closed yet.</summary>
    private static FinancialStatementDto BalanceSheet(GetFinancialStatementQuery request, IReadOnlyList<FinancialStatementRowDto> rows, IReadOnlyList<FinancialStatementRowDto> all)
    {
        var assets = rows.Where(r => r.Type == AccountType.Asset).Sum(r => r.Balance);
        var liabilities = rows.Where(r => r.Type == AccountType.Liability).Sum(r => r.Balance);
        var equity = rows.Where(r => r.Type == AccountType.Equity).Sum(r => r.Balance);
        var profit = all.Where(r => r.Type == AccountType.Income).Sum(r => r.Balance)
            - all.Where(r => r.Type == AccountType.Expense).Sum(r => r.Balance);
        var liabilitiesAndEquity = liabilities + equity + profit;

        return new FinancialStatementDto(
            request.Kind, request.From, request.To, rows, rows.Sum(r => r.Debit), rows.Sum(r => r.Credit),
            NetProfit: profit,
            TotalAssets: assets,
            TotalLiabilitiesAndEquity: liabilitiesAndEquity,
            Balanced: assets == liabilitiesAndEquity);
    }

    /// <summary>The natural balance: assets and expenses grow with debits, the other types with credits.</summary>
    public static decimal Natural(AccountType type, decimal debit, decimal credit) =>
        type is AccountType.Asset or AccountType.Expense ? debit - credit : credit - debit;
}
