using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentLeaves.Common;

/// <summary>
/// Records an approval or rejection of a student leave request: the entity rules, the save and the audit event. The campus
/// approver (DecideStudentLeave) and the homeroom teacher (DecideHomeroomLeave) both use it, so both paths keep the same rules.
/// </summary>
public static class StudentLeaveDecisionWriter
{
    public static async Task RecordAsync(
        IApplicationDbContext context,
        ISecurityAuditLog auditLog,
        TimeProvider clock,
        StudentLeaveRequest leave,
        int deciderId,
        bool approve,
        string? remarks,
        CancellationToken cancellationToken)
    {
        var decidedAt = clock.GetUtcNow();
        if (approve)
        {
            leave.Approve(deciderId, decidedAt, remarks);
        }
        else
        {
            leave.Reject(deciderId, decidedAt, remarks);
        }

        await context.SaveChangesAsync(cancellationToken);
        await auditLog.WriteAsync(
            SecurityAuditEventType.LeaveDecided,
            SecurityAuditOutcome.Success,
            targetType: nameof(StudentLeaveRequest),
            targetId: leave.PublicId.ToString());
    }
}
