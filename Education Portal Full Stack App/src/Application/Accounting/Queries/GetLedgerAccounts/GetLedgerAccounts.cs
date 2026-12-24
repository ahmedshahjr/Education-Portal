using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Queries.GetLedgerAccounts;

/// <summary>Lists the school's chart of accounts by number, with each account's parent and whether it takes postings. Needs the Accounting module.</summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.View)]
public record GetLedgerAccountsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }
}

public class GetLedgerAccountsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;

    public GetLedgerAccountsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<LedgerAccountDto>> Handle(GetLedgerAccountsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var rows = await _context.LedgerAccounts
            .AsNoTracking()
            .Where(a => a.SchoolId == schoolId)
            .OrderBy(a => a.Code)
            .Select(a => new { a.Id, a.PublicId, a.ParentId, a.Tier, a.Code, a.Name, a.Type, a.IsSystemControl, a.IsActive })
            .ToListAsync(cancellationToken);

        // An account is a posting leaf when no other account names it as parent.
        var parents = rows.Where(r => r.ParentId is not null).Select(r => r.ParentId!.Value).ToHashSet();
        var publicIdById = rows.ToDictionary(r => r.Id, r => r.PublicId);

        // The net balance of each account (debit minus credit) over the posted vouchers of the campuses the user may view (EDP-44).
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Accounting, AccessRight.View, cancellationToken);
        var entries = LedgerScope.PostedEntries(_context, schoolId, allowed, campusId: null);
        var balances = await (from l in _context.JournalLines.AsNoTracking().Where(l => l.SchoolId == schoolId)
                              join e in entries on l.JournalEntryId equals e.Id
                              group l by l.LedgerAccountId into g
                              select new { AccountId = g.Key, Net = g.Sum(x => x.Debit - x.Credit) })
            .ToDictionaryAsync(x => x.AccountId, x => x.Net, cancellationToken);

        return rows.Select(r => new LedgerAccountDto(
                r.PublicId,
                r.ParentId is { } parentId ? publicIdById[parentId] : null,
                r.Tier,
                r.Code,
                r.Name,
                r.Type,
                r.IsSystemControl,
                r.IsActive,
                IsPostingLeaf: !parents.Contains(r.Id),
                Balance: balances.GetValueOrDefault(r.Id)))
            .ToList();
    }
}
