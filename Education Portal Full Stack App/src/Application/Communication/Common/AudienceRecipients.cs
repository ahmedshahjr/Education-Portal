using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Communication;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The account ids a school audience reaches, within one school. Shared by school events and broadcasts. A broadcast may narrow
/// the audience to a campus, a class level, a section or a school role (EDP-48); school events always use the whole audience.
/// </summary>
public class AudienceRecipients
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;

    public AudienceRecipients(IApplicationDbContext context, IIdentityService identityService)
    {
        _context = context;
        _identityService = identityService;
    }

    public Task<IReadOnlyList<string>> AccountIdsAsync(int schoolId, EventAudience audience, CancellationToken cancellationToken)
        => AccountIdsAsync(schoolId, audience, AudienceNarrowing.None, cancellationToken);

    public async Task<IReadOnlyList<string>> AccountIdsAsync(int schoolId, EventAudience audience, AudienceNarrowing narrowing, CancellationToken cancellationToken)
    {
        IReadOnlyList<string> accounts;
        if (audience == EventAudience.All && !narrowing.NarrowsPeople)
        {
            accounts = await _identityService.FindAccountIdsAsync(schoolId, null);
        }
        else
        {
            var personIds = await PersonIdsAsync(audience, narrowing, cancellationToken);
            accounts = personIds.Count == 0
                ? []
                : await _identityService.FindAccountIdsAsync(schoolId, personIds);
        }

        if (narrowing.RoleId is { } roleId)
        {
            var roleAccounts = await _context.AccountRoles.AsNoTracking()
                .Where(r => r.SchoolRoleId == roleId)
                .Select(r => r.UserId)
                .ToListAsync(cancellationToken);
            var inRole = roleAccounts.ToHashSet();
            accounts = accounts.Where(inRole.Contains).ToList();
        }

        return accounts;
    }

    /// <summary>The person ids of the audience after the campus and class narrowing. Students are never reached by a staff audience.</summary>
    private async Task<List<int>> PersonIdsAsync(EventAudience audience, AudienceNarrowing narrowing, CancellationToken cancellationToken)
    {
        var people = await _context.UserDetails.AsNoTracking()
            .Select(u => new { u.Id, u.UserType })
            .ToListAsync(cancellationToken);

        var ids = people
            .Where(p => AudienceRules.Reaches(audience, p.UserType))
            .Select(p => p.Id)
            .ToHashSet();

        if (narrowing.CampusId is { } campusId)
        {
            var onCampus = await _context.UserCampuses.AsNoTracking()
                .Where(uc => uc.CampusId == campusId)
                .Select(uc => uc.UserDetailsId)
                .ToListAsync(cancellationToken);
            ids.IntersectWith(onCampus);
        }

        if (narrowing.NarrowsClass)
        {
            var students = await ClassStudentIdsAsync(narrowing, cancellationToken);
            var reached = new HashSet<int>();
            if (audience is EventAudience.All or EventAudience.Students)
            {
                reached.UnionWith(students);
            }

            if ((audience is EventAudience.All or EventAudience.Parents) && students.Count > 0)
            {
                var parents = await _context.ParentStudents.AsNoTracking()
                    .Where(ps => students.Contains(ps.StudentUserDetailsId))
                    .Select(ps => ps.ParentUserDetailsId)
                    .ToListAsync(cancellationToken);
                reached.UnionWith(parents);
            }

            ids.IntersectWith(reached);
        }

        return ids.ToList();
    }

    /// <summary>The students in the section, or in every section of the class level (EDP-48).</summary>
    private async Task<List<int>> ClassStudentIdsAsync(AudienceNarrowing narrowing, CancellationToken cancellationToken)
    {
        var query = from ss in _context.SectionStudents
                    join s in _context.Sections on ss.SectionId equals s.Id
                    join co in _context.ClassOfferings on s.ClassOfferingId equals co.Id
                    select new { ss.SectionId, co.Level, ss.StudentUserDetailsId };

        if (narrowing.SectionId is { } sectionId)
        {
            query = query.Where(x => x.SectionId == sectionId);
        }

        if (narrowing.Grade is { } grade)
        {
            query = query.Where(x => x.Level == grade);
        }

        return await query.Select(x => x.StudentUserDetailsId).Distinct().ToListAsync(cancellationToken);
    }
}
