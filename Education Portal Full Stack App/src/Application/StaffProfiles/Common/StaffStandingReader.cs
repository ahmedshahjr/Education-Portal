using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Common;

/// <summary>Where the given people stand today: employment status and compliance (EDP-52). Reads only the current school.</summary>
internal static class StaffStandingReader
{
    public static async Task<IReadOnlyDictionary<int, StaffStanding>> ReadAsync(
        IApplicationDbContext context,
        int schoolId,
        IReadOnlyCollection<int> personIds,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var exited = await context.ExitClearances
            .AsNoTracking()
            .Where(e => e.SchoolId == schoolId && personIds.Contains(e.StaffUserDetailsId) && e.CompletedAt != null)
            .Select(e => e.StaffUserDetailsId)
            .ToListAsync(cancellationToken);
        var onLeave = await context.LeaveApplications
            .AsNoTracking()
            .Where(l => l.SchoolId == schoolId && personIds.Contains(l.UserDetailsId) && l.Status == LeaveStatus.Approved && l.StartDate <= today && l.EndDate >= today)
            .Select(l => l.UserDetailsId)
            .ToListAsync(cancellationToken);
        var clearances = await context.StaffClearances
            .AsNoTracking()
            .Where(c => c.SchoolId == schoolId && personIds.Contains(c.UserDetailsId))
            .ToListAsync(cancellationToken);

        var exitedIds = exited.ToHashSet();
        var onLeaveIds = onLeave.ToHashSet();
        var standings = clearances
            .GroupBy(c => c.UserDetailsId)
            .ToDictionary(g => g.Key, g => ComplianceOf(g.Select(c => c.StandingOn(today)).ToList()));

        return personIds.Distinct().ToDictionary(
            id => id,
            id => new StaffStanding(
                exitedIds.Contains(id) ? StaffEmploymentStatus.Exited
                    : onLeaveIds.Contains(id) ? StaffEmploymentStatus.OnLeave
                    : StaffEmploymentStatus.Active,
                standings.GetValueOrDefault(id, StaffComplianceStatus.NotRecorded)));
    }

    private static StaffComplianceStatus ComplianceOf(IReadOnlyCollection<ClearanceStanding> standings)
    {
        if (standings.Any(s => s is ClearanceStanding.Failed or ClearanceStanding.Expired))
        {
            return StaffComplianceStatus.NonCompliant;
        }

        if (standings.Contains(ClearanceStanding.Pending))
        {
            return StaffComplianceStatus.Pending;
        }

        return standings.Contains(ClearanceStanding.ExpiringSoon) ? StaffComplianceStatus.ExpiringSoon : StaffComplianceStatus.Compliant;
    }
}

/// <summary>One person's employment status and compliance today.</summary>
internal sealed record StaffStanding(StaffEmploymentStatus Status, StaffComplianceStatus Compliance);
