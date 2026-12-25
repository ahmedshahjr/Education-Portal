using Ardalis.GuardClauses;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>
/// The guardian checks of a hostel out-pass (EDP-89). A boarder leaves only with a guardian whose link to them says they may collect
/// the student. No link, a link without the collection right, or a person of another school is refused: the check fails closed.
/// </summary>
public static class HostelOutPassGuards
{
    /// <summary>
    /// Refuses unless the guardian's link to the student in this school allows collecting them. A refusal is recorded in the security
    /// audit first (SEC-LOG-03), against the given target, then the request fails with 403.
    /// </summary>
    public static async Task EnsureGuardianMayCollectAsync(
        IApplicationDbContext context,
        ISecurityAuditLog auditLog,
        int schoolId,
        int studentUserDetailsId,
        int guardianUserDetailsId,
        string targetType,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        var mayCollect = await context.ParentStudents.AsNoTracking().AnyAsync(
            p => p.SchoolId == schoolId
                && p.StudentUserDetailsId == studentUserDetailsId
                && p.ParentUserDetailsId == guardianUserDetailsId
                && p.CanCollectStudent,
            cancellationToken);
        if (!mayCollect)
        {
            await auditLog.WriteAsync(
                SecurityAuditEventType.HostelOutPassRefused,
                SecurityAuditOutcome.Failure,
                targetType: targetType,
                targetId: targetId.ToString());
            throw new ForbiddenAccessException();
        }
    }

    /// <summary>The internal id of a person of this school, from the public id the API sends. Unknown or foreign people are not found.</summary>
    public static async Task<int> ResolvePersonIdAsync(IApplicationDbContext context, int schoolId, Guid personId, CancellationToken cancellationToken)
    {
        var id = await context.UserDetails.AsNoTracking()
            .Where(u => u.SchoolId == schoolId && u.PublicId == personId)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);
        Guard.Against.NotFound(personId, id);
        return id.Value;
    }
}
