using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetFinancialStatement;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Queries.GetAccountLedger;

/// <summary>
/// One account's ledger for a period: its posted lines with the voucher, the opening balance before the period and the
/// running balance (EDP-47). Campus rules are the same as for the statements. Needs the Accounting module and the view right.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.View)]
public record GetAccountLedgerQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid AccountId { get; init; }

    /// <summary>Only this campus, or every campus the user may view when left out.</summary>
    public Guid? CampusId { get; init; }

    public DateOnly From { get; init; }

    /// <summary>The last day of the period, inclusive.</summary>
    public DateOnly To { get; init; }
}

public class GetAccountLedgerQueryValidator : AbstractValidator<GetAccountLedgerQuery>
{
    public GetAccountLedgerQueryValidator()
    {
        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage(_ => ValidationMessages.StatementPeriodInvalid);
    }
}

public class GetAccountLedgerQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;

    public GetAccountLedgerQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<AccountLedgerDto> Handle(GetAccountLedgerQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Accounting, AccessRight.View, cancellationToken);

        var account = await _context.LedgerAccounts
            .AsNoTracking()
            .Where(a => a.SchoolId == schoolId && a.PublicId == request.AccountId)
            .Select(a => new { a.Id, a.PublicId, a.Code, a.Name, a.Type })
            .FirstOrDefaultAsync(cancellationToken);
        Guard.Against.NotFound(request.AccountId, account);

        var campusId = await ResolveCampusAsync(schoolId, request.CampusId, cancellationToken);
        IQueryable<JournalEntry> entries = _context.JournalEntries.AsNoTracking().Where(e => e.SchoolId == schoolId);
        if (allowed != null)
        {
            entries = entries.Where(e => allowed.Contains(e.CampusId));
        }
        if (campusId is { } campus)
        {
            entries = entries.Where(e => e.CampusId == campus);
        }

        var accountLines = _context.JournalLines
            .AsNoTracking()
            .Where(l => l.SchoolId == schoolId && l.LedgerAccountId == account.Id);

        var opening = await (from l in accountLines
                             join e in entries on l.JournalEntryId equals e.Id
                             where e.EntryDate < request.From
                             select new { l.Debit, l.Credit })
            .ToListAsync(cancellationToken);
        var openingBalance = opening.Sum(x => GetFinancialStatementQueryHandler.Natural(account.Type, x.Debit, x.Credit));

        var lines = await (from l in accountLines
                           join e in entries on l.JournalEntryId equals e.Id
                           where e.EntryDate >= request.From && e.EntryDate <= request.To
                           orderby e.EntryDate, e.Number, l.Position
                           select new { e.PublicId, e.Number, e.EntryDate, e.Narration, l.Debit, l.Credit })
            .ToListAsync(cancellationToken);

        var running = openingBalance;
        var rows = lines.Select(x =>
        {
            running += GetFinancialStatementQueryHandler.Natural(account.Type, x.Debit, x.Credit);
            return new AccountLedgerRowDto(x.PublicId, x.Number, x.EntryDate, x.Narration, x.Debit, x.Credit, running);
        }).ToList();

        return new AccountLedgerDto(account.PublicId, account.Code, account.Name, account.Type, request.From, request.To, openingBalance, rows, running);
    }

    private async Task<int?> ResolveCampusAsync(int schoolId, Guid? publicId, CancellationToken cancellationToken)
    {
        if (publicId is not { } id)
        {
            return null;
        }
        var campus = await _context.Campuses
            .AsNoTracking()
            .Where(c => c.SchoolId == schoolId && c.PublicId == id)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);
        Guard.Against.NotFound(id, campus);
        return campus;
    }
}
