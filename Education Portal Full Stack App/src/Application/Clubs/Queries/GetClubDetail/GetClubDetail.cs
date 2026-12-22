using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;

namespace EducationPortal.Application.Clubs.Queries.GetClubDetail;

/// <summary>A club with its roster and the achievements logged against it. Needs the Academic setup module and the View right.</summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.View)]
public record GetClubDetailQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The club's public id, taken from the route.</summary>
    public Guid ClubId { get; init; }
}

public class GetClubDetailQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetClubDetailQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<ClubDetailDto> Handle(GetClubDetailQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var club = await _context.Clubs.AsNoTracking()
            .FirstOrDefaultAsync(c => c.SchoolId == schoolId && c.PublicId == request.ClubId, cancellationToken);
        Guard.Against.NotFound(request.ClubId, club);
        await _campusAccess.EnsureCampusAsync(club.CampusId, ModuleCode.AcademicSetup, AccessRight.View, cancellationToken);

        var summary = await _context.Clubs.AsNoTracking()
            .Where(c => c.Id == club.Id)
            .Join(_context.Campuses, c => c.CampusId, k => k.Id, (c, k) => new { Club = c, CampusPublicId = k.PublicId })
            .Join(_context.UserDetails, x => x.Club.AdvisorUserDetailsId, u => u.Id, (x, u) => new
            {
                x.Club,
                x.CampusPublicId,
                AdvisorPublicId = u.PublicId,
                AdvisorName = u.FirstName + " " + u.LastName,
            })
            .Select(x => new ClubDto(
                x.Club.PublicId,
                x.CampusPublicId,
                x.Club.Name,
                x.Club.Category,
                x.AdvisorPublicId,
                x.AdvisorName,
                x.Club.Capacity,
                _context.ClubMemberships.Count(m => m.ClubId == x.Club.Id),
                x.Club.Schedule,
                x.Club.IsActive))
            .SingleAsync(cancellationToken);

        var members = await _context.ClubMemberships.AsNoTracking()
            .Where(m => m.ClubId == club.Id)
            .Join(_context.StudentProfiles, m => m.StudentProfileId, s => s.Id, (m, s) => new { s.UserDetailsId })
            .Join(_context.UserDetails, x => x.UserDetailsId, u => u.Id, (x, u) => new { u.PublicId, u.FirstName, u.LastName })
            .OrderBy(x => x.FirstName)
            .ThenBy(x => x.LastName)
            .Select(x => new ClubMemberDto(x.PublicId, x.FirstName + " " + x.LastName))
            .ToListAsync(cancellationToken);

        var achievements = await _context.StudentAchievements.AsNoTracking()
            .Where(a => a.ClubId == club.Id)
            .Join(_context.StudentProfiles, a => a.StudentProfileId, s => s.Id, (a, s) => new { Achievement = a, s.UserDetailsId })
            .Join(_context.UserDetails, x => x.UserDetailsId, u => u.Id, (x, u) => new { x.Achievement, u.PublicId, u.FirstName, u.LastName })
            .OrderByDescending(x => x.Achievement.AchievedOn)
            .Select(x => new StudentAchievementDto(
                x.Achievement.PublicId,
                x.PublicId,
                x.FirstName + " " + x.LastName,
                club.PublicId,
                x.Achievement.Category,
                x.Achievement.Title,
                x.Achievement.AchievedOn,
                x.Achievement.Remarks))
            .ToListAsync(cancellationToken);

        return new ClubDetailDto(summary, members, achievements);
    }
}
