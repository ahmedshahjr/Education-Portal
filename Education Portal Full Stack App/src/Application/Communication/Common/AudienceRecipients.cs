using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Communication;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Common;

/// <summary>The account ids a school audience reaches, within one school. Shared by school events and broadcasts.</summary>
public class AudienceRecipients
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;

    public AudienceRecipients(IApplicationDbContext context, IIdentityService identityService)
    {
        _context = context;
        _identityService = identityService;
    }

    public async Task<IReadOnlyList<string>> AccountIdsAsync(int schoolId, EventAudience audience, CancellationToken cancellationToken)
    {
        if (audience == EventAudience.All)
        {
            return await _identityService.FindAccountIdsAsync(schoolId, null);
        }

        var people = await _context.UserDetails.AsNoTracking()
            .Select(u => new { u.Id, u.UserType })
            .ToListAsync(cancellationToken);

        var personIds = people
            .Where(p => AudienceRules.Reaches(audience, p.UserType))
            .Select(p => p.Id)
            .ToList();

        return await _identityService.FindAccountIdsAsync(schoolId, personIds);
    }
}
