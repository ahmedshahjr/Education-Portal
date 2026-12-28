namespace EducationPortal.Application.Homework.Common;

/// <summary>
/// One assignment of the signed-in teacher's own courses, as the homework queue shows it (EDP-18). Submitted counts the students who
/// handed in; Ungraded counts those still without a score; Total is everyone enrolled in the class.
/// </summary>
public record HomeworkQueueItemDto(
    Guid Id,
    Guid CourseId,
    string CourseName,
    string Title,
    DateTimeOffset DueAt,
    bool IsClosed,
    int Submitted,
    int Ungraded,
    int Total);
