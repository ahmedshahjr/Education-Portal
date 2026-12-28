using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Common;

/// <summary>
/// One lesson on the student's own timetable (EDP-64). It carries the teacher's name, which the shared timetable slot does not.
/// It has the same fields as <c>TimetableSlotDto</c> plus <see cref="TeacherName"/>, so the day views keep working unchanged.
/// </summary>
public sealed record StudentLessonDto(
    Guid Id,
    Guid CourseId,
    string CourseName,
    string TeacherName,
    Weekday Day,
    TimeOnly Start,
    TimeOnly End,
    Guid? CampusId,
    string? Room);
