using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeConcessions;

/// <summary>
/// The concessions of the campuses the user may see, newest first (EDP-40). Filter by campus, status and kind. Needs the Fees
/// module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeConcessionsQuery
{
    public Guid? CampusId { get; init; }

    public FeeConcessionStatus? Status { get; init; }

    public FeeConcessionKind? Kind { get; init; }

    /// <summary>Only the concessions of this academic year, such as 2026-27.</summary>
    public string? AcademicYear { get; init; }
}

public class GetFeeConcessionsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    private readonly IIdentityService _identity;

    public GetFeeConcessionsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identity)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identity = identity;
    }

    public async Task<IReadOnlyList<FeeConcessionDto>> Handle(GetFeeConcessionsQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken);

        var query = _context.FeeConcessions.AsNoTracking().AsQueryable();
        if (allowed is not null)
        {
            query = query.Where(c => allowed.Contains(c.CampusId));
        }

        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            query = query.Where(c => c.CampusId == campusId);
        }

        if (request.Status is { } status)
        {
            query = query.Where(c => c.Status == status);
        }

        if (request.Kind is { } kind)
        {
            query = query.Where(c => c.Kind == kind);
        }

        if (!string.IsNullOrWhiteSpace(request.AcademicYear))
        {
            var year = request.AcademicYear.Trim();
            query = query.Where(c => c.AcademicYear == year);
        }

        var rows = await (
            from c in query
            join p in _context.UserDetails.AsNoTracking() on c.StudentUserDetailsId equals p.Id
            join campus in _context.Campuses.AsNoTracking() on c.CampusId equals campus.Id
            orderby c.Created descending
            select new
            {
                Key = c.Id,
                c.PublicId,
                StudentId = p.PublicId,
                CampusId = campus.PublicId,
                c.AcademicYear,
                c.Kind,
                c.Status,
                c.DiscountType,
                c.Value,
                c.ValidFrom,
                c.ValidTo,
                c.Reason,
                c.ProposedBy,
                c.DecisionBy,
                c.DecisionReason,
            })
            .ToListAsync(cancellationToken);

        var concessionIds = rows.Select(r => r.Key).ToList();
        var heads = await (
            from h in _context.FeeConcessionFeeHeads.AsNoTracking()
            join fh in _context.FeeHeads.AsNoTracking() on h.FeeHeadId equals fh.Id
            where concessionIds.Contains(h.FeeConcessionId)
            select new { h.FeeConcessionId, fh.PublicId, fh.Code })
            .ToListAsync(cancellationToken);
        var headsByConcession = heads.GroupBy(h => h.FeeConcessionId).ToDictionary(g => g.Key, g => g.OrderBy(h => h.Code).ToList());

        var names = await AccountNames.ResolveAsync(_identity, rows.SelectMany(r => new[] { r.ProposedBy, r.DecisionBy }).OfType<string>());

        return rows.Select(r =>
        {
            var named = headsByConcession.TryGetValue(r.Key, out var list) ? list : [];
            return new FeeConcessionDto(
                r.PublicId,
                r.StudentId,
                r.CampusId,
                r.AcademicYear,
                r.Kind,
                r.Status,
                r.DiscountType,
                r.Value,
                r.ValidFrom,
                r.ValidTo,
                r.Reason,
                names[r.ProposedBy],
                r.DecisionBy is { } decider ? names[decider] : null,
                r.DecisionReason,
                named.Select(h => h.PublicId).ToList(),
                named.Select(h => h.Code).ToList());
        }).ToList();
    }
}
