using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyAchievements;

/// <summary>An achievement the signed-in student has been awarded (EDP-64).</summary>
public sealed record MyAchievementDto(Guid Id, string Title, AchievementCategory Category, DateOnly AchievedOn, string? Remarks);

/// <summary>
/// The achievements of the signed-in student, most recent first (EDP-64). Only the student's own rows are read, and only on
/// campuses the user may view in the Clubs module. A student with no achievements sees an empty list. Read only. Needs the
/// Clubs module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Clubs, Right = AccessRight.View)]
public record GetMyAchievementsQuery;

public class GetMyAchievementsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyAchievementsQueryHandler(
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

    public async Task<IReadOnlyList<MyAchievementDto>> Handle(GetMyAchievementsQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var allowedCampuses = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Clubs, AccessRight.View, cancellationToken))?.ToList();
        var profiles = _context.StudentProfiles.AsNoTracking()
            .Where(s => s.UserDetailsId == personId.Value)
            .Select(s => s.Id);

        return await _context.StudentAchievements.AsNoTracking()
            .Where(a => profiles.Contains(a.StudentProfileId) && (allowedCampuses == null || allowedCampuses.Contains(a.CampusId)))
            .OrderByDescending(a => a.AchievedOn)
            .ThenBy(a => a.Id)
            .Select(a => new MyAchievementDto(a.PublicId, a.Title, a.Category, a.AchievedOn, a.Remarks))
            .ToListAsync(cancellationToken);
    }
}
