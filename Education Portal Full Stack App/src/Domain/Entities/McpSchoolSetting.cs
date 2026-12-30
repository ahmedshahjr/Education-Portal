namespace EducationPortal.Domain.Entities;

/// <summary>A school's AI tool access (ADR-029): the school switches it on, and the platform may block it.</summary>
public class McpSchoolSetting : BaseAuditableEntity, ITenantOwned
{
    private McpSchoolSetting()
    {
        // For EF Core.
    }

    public McpSchoolSetting(int schoolId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        SchoolId = schoolId;
    }

    public int SchoolId { get; private set; }

    public bool IsEnabled { get; private set; }

    public bool IsBlockedByPlatform { get; private set; }

    public void SetEnabled(bool enabled) => IsEnabled = enabled;

    public void SetBlockedByPlatform(bool blocked) => IsBlockedByPlatform = blocked;
}
