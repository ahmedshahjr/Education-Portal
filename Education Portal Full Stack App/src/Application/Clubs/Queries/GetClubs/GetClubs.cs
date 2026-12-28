using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Clubs.Queries.GetClubs;

/// <summary>
/// Lists the clubs of the school's campuses, or of one campus, by name. Needs the Academic setup module and the View right.
/// A user limited to some campuses sees only their clubs.
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.View)]
[Authorize(Module = ModuleCode.Clubs)]
public record GetClubsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus's clubs, or every campus when left out.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>Only clubs of this category, or every category when left out (EDP-62).</summary>
    public ClubCategory? Category { get; init; }

    /// <summary>Only active (true) or only inactive (false) clubs, or every club when left out (EDP-62).</summary>
    public bool? IsActive { get; init; }
}

public class GetClubsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetClubsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<ClubDto>> Handle(GetClubsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await CalendarRules.ResolveOptionalCampusAsync(_context, schoolId, request.CampusId, cancellationToken);
        if (campusId is { } campusIdToCheck)
        {
            await _campusAccess.EnsureCampusAsync(campusIdToCheck, ModuleCode.AcademicSetup, AccessRight.View, cancellationToken);
        }

        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.AcademicSetup, AccessRight.View, cancellationToken);

        return await _context.Clubs
            .AsNoTracking()
            .Where(c => c.SchoolId == schoolId && (campusId == null || c.CampusId == campusId))
            .Where(c => allowed == null || allowed.Contains(c.CampusId))
            .Where(c => request.Category == null || c.Category == request.Category)
            .Where(c => request.IsActive == null || c.IsActive == request.IsActive)
            .Join(_context.Campuses, c => c.CampusId, k => k.Id, (c, k) => new { Club = c, CampusPublicId = k.PublicId })
            .OrderBy(x => x.Club.Name)
            .Select(x => new ClubDto(
                x.Club.PublicId,
                x.CampusPublicId,
                x.Club.Name,
                x.Club.Description,
                _context.ClubMemberships.Count(m => m.ClubId == x.Club.Id),
                x.Club.SeatCapacity,
                x.Club.Category,
                x.Club.Schedule,
                x.Club.IsActive,
                ClubRules.AdvisorPublicIdOf(_context, x.Club),
                ClubRules.AdvisorNameOf(_context, x.Club)))
            .ToListAsync(cancellationToken);
    }
}
