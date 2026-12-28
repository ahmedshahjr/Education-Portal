namespace EducationPortal.Domain.Enums;

/// <summary>Which way a campus sync call moved data (EDP-69).</summary>
public enum SyncDirection
{
    /// <summary>The campus sent offline work to the cloud.</summary>
    Push = 1,

    /// <summary>The campus fetched the cloud's changes since its watermark.</summary>
    Pull = 2,
}
