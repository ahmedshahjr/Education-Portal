using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.TeacherPortal.Common;

/// <summary>
/// One lesson on My Teaching Day. <see cref="Level"/> and <see cref="AcademicYear"/> name the class of the course (its class offering);
/// the section is not known, because a course is not yet linked to its sections. <see cref="IsSubstituteCover"/> is true when the
/// signed-in teacher covers this lesson today for an absent teacher (EDP-60).
/// </summary>
public sealed record TeachingDayLessonDto(
    Guid Id,
    Guid CourseId,
    string CourseName,
    Weekday Day,
    TimeOnly Start,
    TimeOnly End,
    Guid? CampusId,
    string? Room,
    ClassLevel? Level,
    string? AcademicYear,
    bool IsSubstituteCover);
