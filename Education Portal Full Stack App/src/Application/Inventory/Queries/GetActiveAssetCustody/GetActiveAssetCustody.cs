using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Inventory.Queries.GetActiveAssetCustody;

/// <summary>
/// The assets that staff hold right now (EDP-68): every open custody period on the campuses the user may view, with the holder,
/// how long they have had it, and whether the holder's open exit clearance is blocked by it. Optional campus filter.
/// Needs the Inventory module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Inventory, Right = AccessRight.View)]
public record GetActiveAssetCustodyQuery
{
    /// <summary>Only the assets held on this campus (campus public id). Refused when the user may not view it.</summary>
    public Guid? CampusId { get; init; }
}

/// <summary>
/// One asset with its holder. <see cref="HolderDepartment"/> is the holder's non-teaching department from the staff record, or null
/// when the holder has no staff record or is a teacher. <see cref="DaysHeld"/> counts the days from the hand-over date to today (UTC).
/// <see cref="BlocksHrExit"/> is true when the holder has an exit clearance still open whose Inventory department is not cleared,
/// so this asset blocks it.
/// </summary>
public sealed record ActiveAssetCustodyDto(
    Guid UnitId,
    Guid CampusId,
    string SerialNumber,
    string Name,
    Guid HolderId,
    string HolderName,
    UserType HolderUserType,
    NonTeachingDepartment? HolderDepartment,
    DateOnly IssuedOn,
    int DaysHeld,
    bool BlocksHrExit);

public class GetActiveAssetCustodyQueryValidator : AbstractValidator<GetActiveAssetCustodyQuery>
{
    public GetActiveAssetCustodyQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).When(q => q.CampusId is not null);
    }
}

public class GetActiveAssetCustodyQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public GetActiveAssetCustodyQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<ActiveAssetCustodyDto>> Handle(GetActiveAssetCustodyQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Inventory, AccessRight.View, cancellationToken);

        int? requestedCampusId = null;
        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Inventory, AccessRight.View, cancellationToken);
            requestedCampusId = campusId;
        }

        var rows = await (
            from log in _context.AssetCustodyLogs.AsNoTracking()
            join unit in _context.InventoryUnits.AsNoTracking() on log.InventoryUnitId equals unit.Id
            join campus in _context.Campuses.AsNoTracking() on log.CampusId equals campus.Id
            join holder in _context.UserDetails.AsNoTracking() on log.UserDetailsId equals holder.Id
            where log.ReturnedOn == null
            where allowed == null || allowed.Contains(log.CampusId)
            where requestedCampusId == null || log.CampusId == requestedCampusId
            orderby log.IssuedOn, unit.SerialNumber
            select new
            {
                unit.PublicId,
                CampusId = campus.PublicId,
                unit.SerialNumber,
                unit.Name,
                HolderId = holder.PublicId,
                HolderName = holder.FirstName + " " + holder.LastName,
                holder.UserType,
                HolderDepartment = _context.StaffProfiles.AsNoTracking()
                    .Where(staff => staff.UserDetailsId == holder.Id)
                    .Select(staff => (NonTeachingDepartment?)staff.Department)
                    .FirstOrDefault(),
                log.IssuedOn,
                BlocksHrExit = _context.ExitClearances.Any(e =>
                    e.StaffUserDetailsId == holder.Id && e.CompletedAt == null && e.InventoryClearedAt == null),
            }).ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        return rows.Select(r => new ActiveAssetCustodyDto(
            r.PublicId,
            r.CampusId,
            r.SerialNumber,
            r.Name,
            r.HolderId,
            r.HolderName,
            r.UserType,
            r.HolderDepartment,
            r.IssuedOn,
            Math.Max(0, today.DayNumber - r.IssuedOn.DayNumber),
            r.BlocksHrExit)).ToList();
    }
}
