using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One student's graded work on an assignment (EDP-61, table <c>lms.AssignmentSubmissions</c>). A teacher records the score and
/// feedback; one row per assignment and student. The score never exceeds the assignment's maximum marks.
/// </summary>
public class AssignmentSubmission : BaseAuditableEntity, ITenantOwned
{
    private AssignmentSubmission()
    {
        // For EF Core.
    }

    private AssignmentSubmission(int schoolId, int campusId, int assignmentId, int studentUserDetailsId)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        AssignmentId = assignmentId;
        StudentUserDetailsId = studentUserDetailsId;
    }

    public static AssignmentSubmission Create(int schoolId, int campusId, int assignmentId, int studentUserDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(assignmentId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);

        return new AssignmentSubmission(schoolId, campusId, assignmentId, studentUserDetailsId);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int AssignmentId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public decimal? Score { get; private set; }

    public string? Feedback { get; private set; }

    /// <summary>The teacher's verdict (Completed, Incomplete or Missing), independent of the score. Null until the teacher marks it.</summary>
    public HomeworkCompletion? Completion { get; private set; }

    /// <summary>When the student marked the work as handed in (EDP-64). Null until then; the first mark is kept.</summary>
    public DateTimeOffset? SubmittedAt { get; private set; }

    /// <summary>Records that the student has handed the work in. Marking it again keeps the first time.</summary>
    public void MarkSubmitted(DateTimeOffset at)
    {
        SubmittedAt ??= at;
    }

    /// <summary>Records the score (0 up to the maximum marks) and the optional feedback. A regrade replaces the earlier one.</summary>
    /// <summary>Removes the teacher's comment on the work, for the retention purge (EDP-61). The score stays: it is the final mark.</summary>
    public void ClearFeedback() => Feedback = null;

    /// <summary>Records the teacher's verdict. It does not change the score or the feedback.</summary>
    public void MarkCompletion(HomeworkCompletion completion) => Completion = completion;

    public void Grade(decimal score, decimal maxMarks, string? feedback)
    {
        if (score < 0 || score > maxMarks)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "The score is between zero and the maximum marks.");
        }

        var trimmed = string.IsNullOrWhiteSpace(feedback) ? null : feedback.Trim();
        if (trimmed is not null)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, Assignment.FeedbackMaxLength, nameof(feedback));
        }

        Score = score;
        Feedback = trimmed;
    }
}
