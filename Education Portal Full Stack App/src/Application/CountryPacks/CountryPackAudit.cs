using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.CountryPacks;

/// <summary>Records which country pack a school was bound to (EDP-26, SEC-LOG-03).</summary>
public static class CountryPackAudit
{
    /// <summary>Writes the binding record. Call it after the binding is committed.</summary>
    public static Task WriteCountryPackBindingAsync(
        this ISecurityAuditLog auditLog,
        int schoolId,
        string? packCode,
        int? packVersion,
        string? actorUserId = null) =>
        auditLog.WriteAsync(
            SecurityAuditEventType.SchoolCountryChanged,
            SecurityAuditOutcome.Success,
            actorUserId: actorUserId,
            targetType: nameof(School),
            targetId: schoolId.ToString(CultureInfo.InvariantCulture),
            details: string.Create(CultureInfo.InvariantCulture, $"Country pack {packCode} version {packVersion}."));
}
