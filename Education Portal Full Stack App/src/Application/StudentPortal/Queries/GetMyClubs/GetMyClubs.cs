using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyClubs;

/// <summary>A club the signed-in student belongs to, with the campus it meets at (EDP-64).</summary>
public sealed record MyClubDto(Guid Id, Guid CampusId, string Name, string? Description);

/// <summary>
/// The clubs the signed-in student is a member of (EDP-64), by name. Only the student's own memberships are read, and only clubs
/// on campuses the user may view in the Clubs module. A student with no membership sees an empty list. Read only. Needs the
/// Clubs module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Clubs, Right = AccessRight.View)]
public record GetMyClubsQuery;

public class GetMyClubsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyClubsQueryHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyClubDto>> Handle(GetMyClubsQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var allowedCampuses = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Clubs, AccessRight.View, cancellationToken))?.ToList();
        var memberships = _context.ClubMemberships.AsNoTracking()
            .Where(m => m.StudentUserDetailsId == personId.Value)
            .Select(m => m.ClubId);

        return await (
            from club in _context.Clubs.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on club.CampusId equals campus.Id
            where memberships.Contains(club.Id)
                && (allowedCampuses == null || allowedCampuses.Contains(club.CampusId))
            orderby club.Name, club.Id
            select new MyClubDto(club.PublicId, campus.PublicId, club.Name, club.Description))
            .ToListAsync(cancellationToken);
    }
}
