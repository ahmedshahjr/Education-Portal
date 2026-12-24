using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// Turns the public ids of a broadcast's narrowing into internal ids and checks the sender may reach them (EDP-48). A campus
/// and a section must be campuses the sender may act on. A class level must name a campus too, for a sender limited to some
/// campuses, so a class of another campus is never reached.
/// </summary>
public static class AudienceNarrowingResolver
{
    public static async Task<AudienceNarrowing> ResolveAsync(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        Guid? campusId,
        ClassLevel? grade,
        Guid? sectionId,
        Guid? roleId,
        CancellationToken cancellationToken)
    {
        int? campus = null;
        if (campusId is { } campusPublicId)
        {
            campus = await context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            await campusAccess.EnsureCampusAsync(campus.Value, cancellationToken);
        }

        int? section = null;
        if (sectionId is { } sectionPublicId)
        {
            section = await context.Sections.ResolveIdAsync(sectionPublicId, cancellationToken);
            var sectionCampus = await context.Sections.AsNoTracking()
                .Where(s => s.Id == section)
                .Select(s => s.CampusId)
                .FirstAsync(cancellationToken);
            await campusAccess.EnsureCampusAsync(sectionCampus, cancellationToken);
        }

        if (grade is not null && campus is null)
        {
            var allowed = await campusAccess.GetAllowedCampusIdsAsync(cancellationToken);
            if (allowed is not null)
            {
                throw new ForbiddenAccessException();
            }
        }

        int? role = null;
        if (roleId is { } rolePublicId)
        {
            role = await context.SchoolRoles.ResolveIdAsync(rolePublicId, cancellationToken);
        }

        return new AudienceNarrowing(campus, grade, section, role);
    }
}
