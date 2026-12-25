using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildHomework;

/// <summary>
/// A homework published to one of a child's classes, as a parent sees it (EDP-65). It carries no submission, mark or feedback:
/// the parent view never shows the child's own work, so those fields do not exist on this type.
/// </summary>
public sealed record ChildHomeworkDto(
    Guid Id,
    Guid CourseId,
    string CourseName,
    Guid CampusId,
    string Title,
    string? Instructions,
    DateTimeOffset PublishedAt,
    DateTimeOffset DueAt,
    AssignmentSubmissionMode SubmissionMode);
