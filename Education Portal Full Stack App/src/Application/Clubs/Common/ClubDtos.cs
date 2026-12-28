using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Clubs.Common;

/// <summary>A club of a campus with the size of its roster. Ids are public ids (ENG-ID-02).</summary>
public sealed record ClubDto(
    Guid Id,
    Guid CampusId,
    string Name,
    string? Description,
    int Members,
    int SeatCapacity,
    ClubCategory Category,
    string? Schedule,
    bool IsActive,
    Guid? FacultyAdvisorId,
    string? FacultyAdvisorName);

/// <summary>A student on a club's roster. <see cref="StudentId"/> is the student's person id, as the student directory returns it.</summary>
public sealed record ClubMemberDto(Guid StudentId, string Name);

/// <summary>An achievement of a student. <see cref="ClubId"/> is <c>null</c> when it does not come from a club.</summary>
public sealed record StudentAchievementDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    Guid? ClubId,
    AchievementCategory Category,
    string Title,
    DateOnly AchievedOn,
    string? Remarks);

/// <summary>A club with its roster and its achievements (the achievements of its members, logged against the club).</summary>
public sealed record ClubDetailDto(ClubDto Club, IReadOnlyList<ClubMemberDto> Members, IReadOnlyList<StudentAchievementDto> Achievements);
