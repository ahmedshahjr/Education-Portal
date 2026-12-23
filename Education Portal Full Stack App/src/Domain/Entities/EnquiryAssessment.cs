using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// An entrance test or interview for an admission enquiry (the table <c>EnquiryAssessments</c>, EDP-28). The officer schedules it with
/// its maximum marks, then records the score and the interviewer's remarks; the score must lie between zero and the maximum marks.
/// Owned by the school and removed with the enquiry.
/// </summary>
public class EnquiryAssessment : BaseAuditableEntity, ITenantOwned
{
    public const int RemarksMaxLength = 1000;

    private EnquiryAssessment()
    {
        // For EF Core.
        Enquiry = null!;
    }

    /// <summary>
    /// Books a test or interview for an open enquiry. The assessment takes the enquiry's campus. An enquiry that is Enrolled or Closed
    /// cannot get a new assessment.
    /// </summary>
    public static EnquiryAssessment Schedule(AdmissionEnquiry enquiry, AssessmentKind kind, DateTimeOffset scheduledAt, decimal maxMarks)
    {
        ArgumentNullException.ThrowIfNull(enquiry);

        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        if (scheduledAt == default)
        {
            throw new ArgumentOutOfRangeException(nameof(scheduledAt), scheduledAt, "An assessment needs a time.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxMarks, nameof(maxMarks));

        if (enquiry.Status is EnquiryStatus.Enrolled or EnquiryStatus.Closed)
        {
            throw new InvalidOperationException("A finished enquiry cannot be changed.");
        }

        return new EnquiryAssessment
        {
            SchoolId = enquiry.SchoolId,
            EnquiryId = enquiry.Id,
            Enquiry = enquiry,
            CampusId = enquiry.CampusId,
            Kind = kind,
            ScheduledAt = scheduledAt,
            MaxMarks = maxMarks,
            Status = AssessmentStatus.Scheduled,
        };
    }

    public int SchoolId { get; private set; }

    public int EnquiryId { get; private set; }

    public AdmissionEnquiry Enquiry { get; private set; }

    public int CampusId { get; private set; }

    public AssessmentKind Kind { get; private set; }

    public DateTimeOffset ScheduledAt { get; private set; }

    /// <summary>The score, set when the result is recorded. Never below zero and never above <see cref="MaxMarks"/>.</summary>
    public decimal? Score { get; private set; }

    public decimal MaxMarks { get; private set; }

    public string? InterviewerRemarks { get; private set; }

    public AssessmentStatus Status { get; private set; }

    /// <summary>
    /// Records the score and the interviewer's remarks. The score must satisfy <c>0 &lt;= score &lt;= MaxMarks</c>, and the assessment
    /// must still be Scheduled: a recorded result is not overwritten.
    /// </summary>
    public void RecordResult(decimal score, string? remarks)
    {
        if (Status != AssessmentStatus.Scheduled)
        {
            throw new InvalidOperationException("A result is recorded once, for an assessment that is still scheduled.");
        }

        if (score < 0 || score > MaxMarks)
        {
            throw new ArgumentOutOfRangeException(nameof(score), score, $"The score must be between 0 and {MaxMarks}.");
        }

        var trimmed = remarks?.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, RemarksMaxLength, nameof(remarks));
        }

        Score = score;
        InterviewerRemarks = string.IsNullOrEmpty(trimmed) ? null : trimmed;
        Status = AssessmentStatus.Completed;
    }
}
