using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.TeacherPortal.Queries.GetMyCampuses;

/// <summary>
/// The campuses the signed-in person is assigned to, with their names, for the campus filter on My Teaching Day (EDP-18).
/// The person comes from the signed-in account, never from a parameter. It needs the Timetable module only, not the Campus
/// module's rights, because a teacher reads their own campuses and nothing else.
/// </summary>
[Authorize(Module = ModuleCode.Timetable)]
public record GetMyCampusesQuery;

public sealed record MyCampusDto(Guid Id, string Name);

public class GetMyCampusesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyCampusesQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyCampusDto>> Handle(GetMyCampusesQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var campusIds = await _context.UserCampuses
            .AsNoTracking()
            .Where(uc => uc.UserDetailsId == personId.Value)
            .Select(uc => uc.CampusId)
            .ToListAsync(cancellationToken);

        return await _context.Campuses
            .AsNoTracking()
            .Where(c => campusIds.Contains(c.Id))
            .OrderBy(c => c.Name)
            .Select(c => new MyCampusDto(c.PublicId, c.Name))
            .ToListAsync(cancellationToken);
    }
}
