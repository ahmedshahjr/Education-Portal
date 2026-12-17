using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Licensing.Common;

/// <summary>
/// Read-Only Restricted Mode (EDP-21). An offline school whose lease is missing, expired or rolled back refuses every
/// operational write with <see cref="LicenseRestrictedException"/>, and the refusal is audited. Cloud schools are never
/// checked beyond one read of their state.
/// </summary>
public sealed class LicenseGate(IApplicationDbContext context, ISecurityAuditLog auditLog, TimeProvider clock) : ILicenseGate
{
    public async Task EnsureWritableAsync(int schoolId, CancellationToken cancellationToken)
    {
        var offline = await context.LicenseStates
            .AsNoTracking()
            .Where(s => s.SchoolId == schoolId)
            .Select(s => s.OfflineDeployment)
            .SingleOrDefaultAsync(cancellationToken);

        if (!offline)
        {
            return;
        }

        var state = await context.LicenseStates.AsNoTracking().SingleAsync(s => s.SchoolId == schoolId, cancellationToken);
        var current = await LicenseReader.CurrentLeaseAsync(context, schoolId, cancellationToken);
        var status = LicenseRules.Evaluate(offlineDeployment: true, current, state.LastObservedUtc, clock.GetUtcNow());

        if (!LicenseRules.IsRestricted(status))
        {
            return;
        }

        await auditLog.WriteAsync(
            SecurityAuditEventType.LicenseWriteBlocked,
            SecurityAuditOutcome.Failure,
            targetType: nameof(LicenseLease),
            targetId: status.ToString());

        throw new LicenseRestrictedException(status);
    }
}
