using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildHomework;

/// <summary>
/// A homework published to one of a child's classes, as a parent sees it (EDP-65). It carries no mark, feedback or submitted work:
/// the parent view never shows the child's own work, so those fields do not exist on this type. Besides the teacher's worksheets, it shows only the teacher's verdict
/// (EDP-61, null until the teacher marks the child) and whether the child handed the work in after the due date.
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
    AssignmentSubmissionMode SubmissionMode,
    HomeworkCompletion? Completion,
    bool IsLate,
    IReadOnlyList<HomeworkFileInfoDto> Worksheets);
