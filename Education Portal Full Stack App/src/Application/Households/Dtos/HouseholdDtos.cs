namespace EducationPortal.Application.Households.Dtos;

/// <summary>One row of the households list. Guardian fields come from the first guardian with legal custody, when there is one.</summary>
public sealed record HouseholdListItemDto(
    Guid Id,
    string Code,
    string? PrimaryGuardianName,
    string? PrimaryGuardianPhone,
    int LinkedStudentsCount);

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

/// <summary>A student linked to the household, with their class when the admission form has one.</summary>
public sealed record HouseholdSiblingDto(Guid StudentId, string FirstName, string LastName, string ClassApplied);

/// <summary>A household's profile: its guardians and its students.</summary>
public sealed record HouseholdProfileDto(
    Guid Id,
    string Code,
    IReadOnlyList<HouseholdGuardianDto> Guardians,
    IReadOnlyList<HouseholdSiblingDto> Siblings);
