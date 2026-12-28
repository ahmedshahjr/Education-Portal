using System.ComponentModel.DataAnnotations;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>
/// The <c>HostelOutPassRetention</c> configuration section (EDP-89, ADR-028). The daily job deletes a boarder's out-passes once
/// <see cref="RetentionMonths"/> have passed since the boarder left the school. The default is 12 months, the period the
/// user chose on 2026-12-24.
/// </summary>
public sealed class HostelOutPassRetentionOptions
{
    public const string SectionName = "HostelOutPassRetention";

    /// <summary>The period the user chose; the configuration may change it, the code default stays here.</summary>
    public const int DefaultRetentionMonths = 12;

    /// <summary>When false, the job is not scheduled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>A Quartz cron expression, always read in UTC. The default is every day at 01:30 UTC.</summary>
    [Required]
    public string Schedule { get; set; } = "0 30 1 * * ?";

    /// <summary>Months after the leaving date that the passes are kept.</summary>
    [Range(1, 120)]
    public int RetentionMonths { get; set; } = DefaultRetentionMonths;
}
