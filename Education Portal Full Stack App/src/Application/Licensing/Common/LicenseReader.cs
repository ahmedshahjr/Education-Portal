using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Licensing.Common;

/// <summary>Reads a school's licence state. Every read goes through the tenant query filters of the context (ADR-026).</summary>
public static class LicenseReader
{
    /// <summary>The lease in force: the one with the highest sequence number, or <c>null</c> when none was uploaded.</summary>
    public static Task<LicenseLease?> CurrentLeaseAsync(IApplicationDbContext context, int schoolId, CancellationToken cancellationToken) =>
        context.LicenseLeases
            .AsNoTracking()
            .Where(l => l.SchoolId == schoolId)
            .OrderByDescending(l => l.SequenceNumber)
            .FirstOrDefaultAsync(cancellationToken);
}
