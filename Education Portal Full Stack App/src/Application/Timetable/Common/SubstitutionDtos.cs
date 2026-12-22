using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Timetable.Common;

/// <summary>
/// A lesson on a date whose teacher is on approved leave. <see cref="Status"/> is <c>Uncovered</c> when no substitute is
/// assigned for that date, otherwise <c>Covered</c> with the substitute's name and the assignment's public id.
/// </summary>
public sealed record SubstitutionPeriodDto(
    Guid SlotId,
    DateOnly Date,
    Weekday Day,
    TimeOnly Start,
    TimeOnly End,
    Guid CampusId,
    string CourseName,
    Guid AbsentTeacherId,
    string AbsentTeacherName,
    SubstitutionStatus Status,
    Guid? AssignmentId,
    Guid? SubstituteId,
    string? SubstituteName);

/// <summary>A teacher who can cover a lesson: eligible, free at that time, and with <see cref="WeeklyPeriods"/> lessons a week.</summary>
public sealed record SubstituteCandidateDto(Guid Id, string Name, int WeeklyPeriods);
