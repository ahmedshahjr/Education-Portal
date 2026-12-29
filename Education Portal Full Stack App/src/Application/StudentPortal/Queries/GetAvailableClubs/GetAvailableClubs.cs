using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentPortal.Queries.GetAvailableClubs;

/// <summary>A club on one of the student's campuses that the student may ask to join (EDP-17).</summary>
public sealed record AvailableClubDto(Guid Id, Guid CampusId, string Name, string? Description, bool HasPendingRequest);

/// <summary>
/// The active clubs on the signed-in student's campuses that the student does not belong to yet (EDP-17). A club the student has
/// already asked to join shows as pending. Read only. Needs the Clubs module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Clubs, Right = AccessRight.View)]
public record GetAvailableClubsQuery;

public class GetAvailableClubsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetAvailableClubsQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<AvailableClubDto>> Handle(GetAvailableClubsQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        return await (
            from club in _context.Clubs.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on club.CampusId equals campus.Id
            where club.IsActive
                && _context.UserCampuses.Any(uc => uc.UserDetailsId == personId.Value && uc.CampusId == club.CampusId)
                && !_context.ClubMemberships.Any(m => m.ClubId == club.Id && m.StudentUserDetailsId == personId.Value)
            orderby club.Name, club.Id
            select new AvailableClubDto(
                club.PublicId,
                campus.PublicId,
                club.Name,
                club.Description,
                _context.ClubJoinRequests.Any(r => r.ClubId == club.Id && r.StudentUserDetailsId == personId.Value && r.DecidedAt == null)))
            .ToListAsync(cancellationToken);
    }
}
