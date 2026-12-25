using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Homework.Common;

/// <summary>A published assignment as the API returns it. Ids are public (Guid), never the internal int (ADR-008).</summary>
public sealed record AssignmentDto(
    Guid Id,
    Guid CourseId,
    Guid CampusId,
    string Title,
    string? Instructions,
    DateTimeOffset PublishedAt,
    DateTimeOffset DueAt,
    AssignmentSubmissionMode SubmissionMode,
    decimal? MaxMarks,
    int SubmittedCount,
    int RosterCount,
    bool IsClosed,
    string CourseName,
    string ClassLevel,
    string SectionNames,
    string CampusName,
    string TeacherName);

/// <summary>
/// One student of the course's class (with the roll number in the class, null when none) and the score and feedback recorded for an assignment (null until graded), when the student
/// handed it in (null until then) and the files they uploaded, so the teacher can download each one (EDP-61).
/// </summary>
public sealed record AssignmentSubmissionDto(
    Guid StudentId,
    string FirstName,
    string LastName,
    string? RollNumber,
    decimal? Score,
    string? Feedback,
    DateTimeOffset? SubmittedAt,
    IReadOnlyList<HomeworkFileInfoDto> Files,
    HomeworkCompletion? Completion,
    bool IsLate);
