namespace EducationPortal.Domain.Enums;

/// <summary>The file a dashboard export is written as (EDP-50).</summary>
public enum DashboardExportFormat
{
    /// <summary>A comma-separated table.</summary>
    Csv = 1,

    /// <summary>A PDF table.</summary>
    Pdf = 2,
}
