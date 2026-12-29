using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetStaffClearanceHistory;

/// <summary>
/// The verification history of one clearance (EDP-53), newest first, read from the append-only change audit (ADR-016).
/// Needs the View right on HR and payroll and the clearance's campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetStaffClearanceHistoryQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The clearance's public id.</summary>
    public Guid Id { get; init; }
}

public class GetStaffClearanceHistoryQueryValidator : AbstractValidator<GetStaffClearanceHistoryQuery>
{
    public GetStaffClearanceHistoryQueryValidator()
    {
        RuleFor(q => q.Id).NotEmpty();
    }
}

public class GetStaffClearanceHistoryQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IIdentityService _identityService;

    public GetStaffClearanceHistoryQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IIdentityService identityService)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _identityService = identityService;
    }

    public async Task<IReadOnlyList<StaffClearanceHistoryDto>> Handle(GetStaffClearanceHistoryQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var id = await _context.StaffClearances.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.Id, cancellationToken);
        var campusId = await _context.StaffClearances.Where(c => c.Id == id).Select(c => c.CampusId).SingleAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        var entries = await _context.ChangeAuditEntries
            .AsNoTracking()
            .Where(e => e.SchoolId == schoolId && e.EntityType == nameof(StaffClearance) && e.EntityId == request.Id)
            .OrderBy(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .Select(e => new { e.OccurredAt, e.ActorUserId, e.Changes })
            .ToListAsync(cancellationToken);

        var names = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var actor in entries.Select(e => e.ActorUserId).OfType<string>().Distinct())
        {
            names[actor] = await _identityService.GetUserNameAsync(actor);
        }

        // Each entry holds only what changed, so the status and expiry date are carried forward from the earlier ones.
        var state = new ClearanceState(ClearanceStatus.Pending, null);
        var history = new List<StaffClearanceHistoryDto>(entries.Count);
        foreach (var entry in entries)
        {
            state = state.Apply(entry.Changes);
            var actorName = entry.ActorUserId is { } actor ? names.GetValueOrDefault(actor) : null;
            history.Add(new StaffClearanceHistoryDto(entry.OccurredAt, actorName, state.Status, state.ExpiryDate));
        }

        history.Reverse();
        return history;
    }
}
