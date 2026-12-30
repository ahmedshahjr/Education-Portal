using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Queries.GetJournalVouchers;

/// <summary>Lists the school's vouchers, newest first, for the campuses the user may view. Needs the Accounting module.</summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.View)]
public record GetJournalVouchersQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus's vouchers, or every campus the user may see when left out.</summary>
    public Guid? CampusId { get; init; }
}

public class GetJournalVouchersQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;

    public GetJournalVouchersQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<JournalVoucherDto>> Handle(GetJournalVouchersQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Accounting, AccessRight.View, cancellationToken);

        var campusPublicId = request.CampusId;
        var campusIds = await _context.Campuses
            .Where(c => c.SchoolId == schoolId)
            .Select(c => new { c.Id, c.PublicId })
            .ToDictionaryAsync(c => c.Id, c => c.PublicId, cancellationToken);

        // Resolved here, not in the query below: EF Core cannot translate a lookup in the in-memory dictionary.
        var wantedCampusIds = campusIds.Where(c => c.Value == campusPublicId).Select(c => c.Key).ToList();

        var rows = await _context.JournalEntries
            .AsNoTracking()
            .Where(e => e.SchoolId == schoolId)
            .Where(e => allowed == null || allowed.Contains(e.CampusId))
            .Where(e => campusPublicId == null || wantedCampusIds.Contains(e.CampusId))
            .OrderByDescending(e => e.EntryDate)
            .ThenByDescending(e => e.Number)
            .Select(e => new { e.Id, e.PublicId, e.Number, e.Type, e.EntryDate, e.CampusId, e.Narration, e.Amount, e.Source, e.Status, e.ReversesId, e.ApprovedAt })
            .ToListAsync(cancellationToken);

        var publicIdOf = rows.ToDictionary(r => r.Id, r => r.PublicId);
        return rows.Select(r => new JournalVoucherDto(
                r.PublicId,
                r.Number,
                r.Type,
                r.EntryDate,
                // A deleted campus keeps its vouchers in the books; it has no campus to name.
                campusIds.GetValueOrDefault(r.CampusId),
                r.Narration,
                r.Amount,
                r.Source,
                r.Status,
                r.ReversesId is { } reversed ? publicIdOf.GetValueOrDefault(reversed) : null,
                r.ApprovedAt))
            .ToList();
    }
}
