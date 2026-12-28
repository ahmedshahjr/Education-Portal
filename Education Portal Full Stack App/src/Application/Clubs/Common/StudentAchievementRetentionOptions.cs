using System.ComponentModel.DataAnnotations;

namespace EducationPortal.Application.Clubs.Common;

/// <summary>
/// The <c>StudentAchievementRetention</c> configuration section (EDP-62). The daily job removes the achievements dated in an academic
/// year that closed <see cref="RetentionYears"/> years ago. The default is 5 years, the same period as the homework retention.
/// </summary>
public sealed class StudentAchievementRetentionOptions
{
    public const string SectionName = "StudentAchievementRetention";

    /// <summary>The period the homework retention uses; the configuration may change it, the code default stays here.</summary>
    public const int DefaultRetentionYears = 5;

    /// <summary>When false, the job is not scheduled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>A Quartz cron expression, always read in UTC. The default is every day at 02:30 UTC.</summary>
    [Required]
    public string Schedule { get; set; } = "0 30 2 * * ?";

    /// <summary>Years after the academic year closed that its achievements are kept.</summary>
    [Range(1, 50)]
    public int RetentionYears { get; set; } = DefaultRetentionYears;
}
