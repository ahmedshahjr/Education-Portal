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

    /// <summary>True once the due date has passed: a student can no longer hand work in (EDP-64).</summary>
    public bool IsPastDue(DateTimeOffset now) => now > DueAt;

    public AssignmentSubmissionMode SubmissionMode { get; private set; }

    /// <summary>The most marks a student can get, or null when the assignment is not scored.</summary>
    public decimal? MaxMarks { get; private set; }

    /// <summary>When the teacher closed the assignment, or null while it is open. A closed assignment takes no more hand-ins.</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    /// <summary>When the teacher archived the assignment, or null. An archived assignment is hidden from the list but kept.</summary>
    public DateTimeOffset? ArchivedAt { get; private set; }

    public bool IsClosed => ClosedAt is not null;

    /// <summary>Closes the assignment. Closing it again keeps the first time.</summary>
    public void Close(DateTimeOffset at) => ClosedAt ??= at;

    /// <summary>
    /// Changes the title, instructions and due time (EDP-61). The due time is never before the publish time. Maximum marks stay as
    /// published, because a change would re-score the hand-ins already graded.
    /// </summary>
    public void ChangeDetails(string title, string? instructions, DateTimeOffset dueAt)
    {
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

        if (dueAt < PublishedAt)
        {
            throw new ArgumentException("An assignment is due at or after the time it is published.", nameof(dueAt));
        }

        Title = trimmedTitle;
        Instructions = trimmedInstructions;
        DueAt = dueAt;
    }

    /// <summary>Archives the assignment. Archiving it again keeps the first time. Nothing is deleted: hand-ins stay for the record.</summary>
    public void Archive(DateTimeOffset at) => ArchivedAt ??= at;
}
