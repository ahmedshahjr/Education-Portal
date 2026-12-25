using System.ComponentModel.DataAnnotations;

namespace EducationPortal.Application.Homework.Common;

/// <summary>
/// The <c>HomeworkSubmissionRetention</c> configuration section (EDP-61). The daily job removes a closed academic year's homework
/// files and teachers' comments <see cref="RetentionYears"/> years after the year closed. The final marks are kept.
/// The default is 5 years, the period the user chose on 2026-12-25.
/// </summary>
public sealed class HomeworkSubmissionRetentionOptions
{
    public const string SectionName = "HomeworkSubmissionRetention";

    /// <summary>The period the user chose; the configuration may change it, the code default stays here.</summary>
    public const int DefaultRetentionYears = 5;

    /// <summary>When false, the job is not scheduled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>A Quartz cron expression, always read in UTC. The default is every day at 02:00 UTC.</summary>
    [Required]
    public string Schedule { get; set; } = "0 0 2 * * ?";

    /// <summary>Years after the academic year closed that its homework files and comments are kept.</summary>
    [Range(1, 50)]
    public int RetentionYears { get; set; } = DefaultRetentionYears;
}
