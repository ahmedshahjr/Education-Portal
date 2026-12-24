using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Households.Dtos;

/// <summary>One row of the households list. Guardian fields come from the first guardian with legal custody, when there is one.</summary>
public sealed record HouseholdListItemDto(
    Guid Id,
    string Code,
    string? PrimaryGuardianName,
    string? PrimaryGuardianPhone,
    int LinkedStudentsCount,
    IReadOnlyList<string> Campuses);

/// <summary>One guardian's link to one student of the household, with the four authority flags.</summary>
public sealed record HouseholdGuardianDto(
    Guid GuardianId,
    string GuardianName,
    string? GuardianPhone,
    Guid StudentId,
    string StudentName,
    bool HasLegalCustody,
    bool CanCollectStudent,
    bool ReceivesAcademicNotices,
    bool ReceivesFinancialNotices);

/// <summary>
/// A student linked to the household: the class on the admission form, the level of the class they are in now (when they
/// have an active enrolment), their status, and the campuses they belong to that the user may see.
/// </summary>
public sealed record HouseholdSiblingDto(
    Guid StudentId,
    string FirstName,
    string LastName,
    string ClassApplied,
    ClassLevel? CurrentLevel,
    string? Section,
    StudentStatus Status,
    IReadOnlyList<string> Campuses);

/// <summary>A household's profile: its guardians and its students.</summary>
public sealed record HouseholdProfileDto(
    Guid Id,
    string Code,
    IReadOnlyList<HouseholdGuardianDto> Guardians,
    IReadOnlyList<HouseholdSiblingDto> Siblings);
