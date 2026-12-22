using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A homework or graded assignment that a teacher publishes to a course (EDP-61, table <c>lms.Assignments</c>). Published to the
/// course's students and parents; the due time is never before the publish time.
/// </summary>
public class Assignment : BaseAuditableEntity, ITenantOwned
{
    public const int TitleMaxLength = 200;
    public const int InstructionsMaxLength = 4000;
    public const int FeedbackMaxLength = 1000;

    private Assignment()
    {
        // For EF Core.
    }

    private Assignment(int schoolId, int courseId, int campusId, string title, string? instructions, DateTimeOffset publishedAt, DateTimeOffset dueAt, AssignmentSubmissionMode submissionMode, decimal? maxMarks)
    {
        SchoolId = schoolId;
        CourseId = courseId;
        CampusId = campusId;
        Title = title;
        Instructions = instructions;
        PublishedAt = publishedAt;
        DueAt = dueAt;
        SubmissionMode = submissionMode;
        MaxMarks = maxMarks;
    }

    public static Assignment Create(int schoolId, int courseId, int campusId, string title, string? instructions, DateTimeOffset publishedAt, DateTimeOffset dueAt, AssignmentSubmissionMode submissionMode, decimal? maxMarks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(courseId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("An assignment needs a title.", nameof(title));
        }

        var trimmedTitle = title.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedTitle.Length, TitleMaxLength, nameof(title));

        var trimmedInstructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim();
        if (trimmedInstructions is not null)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedInstructions.Length, InstructionsMaxLength, nameof(instructions));
        }

        if (dueAt < publishedAt)
        {
            throw new ArgumentException("An assignment is due at or after the time it is published.", nameof(dueAt));
        }

        if (maxMarks is { } marks && marks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxMarks), "Maximum marks are above zero.");
        }

        return new Assignment(schoolId, courseId, campusId, trimmedTitle, trimmedInstructions, publishedAt, dueAt, submissionMode, maxMarks);
    }

    public int SchoolId { get; private set; }

    public int CourseId { get; private set; }

    public int CampusId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Instructions { get; private set; }

    public DateTimeOffset PublishedAt { get; private set; }

    public DateTimeOffset DueAt { get; private set; }

    public AssignmentSubmissionMode SubmissionMode { get; private set; }

    /// <summary>The most marks a student can get, or null when the assignment is not scored.</summary>
    public decimal? MaxMarks { get; private set; }
}
