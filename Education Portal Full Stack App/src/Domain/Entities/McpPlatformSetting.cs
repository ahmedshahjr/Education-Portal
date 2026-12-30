namespace EducationPortal.Domain.Entities;

/// <summary>
/// The platform's switch for AI tool access (ADR-029): one row, platform data, off until the master tenant turns it on.
/// </summary>
public class McpPlatformSetting : BaseAuditableEntity
{
    public bool IsEnabled { get; private set; }

    public void SetEnabled(bool enabled) => IsEnabled = enabled;
}
