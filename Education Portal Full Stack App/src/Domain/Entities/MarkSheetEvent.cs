using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One step in the history of a mark sheet (the table <c>MarkSheetEvents</c>, EDP-36): what happened, who did it, when and, for a
/// return or a reopening, why. Only <see cref="MarkSheet"/> writes it, and it is never changed. Covered by the tenant filter.
/// </summary>
public class MarkSheetEvent : BaseAuditableEntity, ITenantOwned
{
    private MarkSheetEvent()
    {
        // For EF Core.
    }

    internal MarkSheetEvent(int schoolId, MarkSheetAction action, string accountId, DateTimeOffset at, string? remarks)
    {
        SchoolId = schoolId;
        Action = action;
        AccountId = accountId;
        OccurredAt = at;
        Remarks = remarks;
    }

    public int SchoolId { get; private set; }

    public int MarkSheetId { get; private set; }

    public MarkSheetAction Action { get; private set; }

    public string AccountId { get; private set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; private set; }

    public string? Remarks { get; private set; }
}
