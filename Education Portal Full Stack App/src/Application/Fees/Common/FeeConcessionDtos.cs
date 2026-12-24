using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// A concession of a student (EDP-40). <see cref="StudentId"/> is the student's person public id. <see cref="FeeHeadIds"/> and
/// <see cref="FeeHeadCodes"/> list the fee heads it applies to; both are empty when it applies to every fee head.
/// </summary>
public record FeeConcessionDto(
    Guid Id,
    Guid StudentId,
    Guid CampusId,
    string AcademicYear,
    FeeConcessionKind Kind,
    FeeConcessionStatus Status,
    FeeDiscountType DiscountType,
    decimal Value,
    DateOnly ValidFrom,
    DateOnly ValidTo,
    string Reason,
    string ProposedBy,
    string? DecisionBy,
    string? DecisionReason,
    IReadOnlyList<Guid> FeeHeadIds,
    IReadOnlyList<string> FeeHeadCodes);

/// <summary>
/// A student's place among the active students of its household, oldest admission first (EDP-40). A student with no household
/// is rank 1 of 1. Rank 2 and later are the siblings that the sibling discount applies to.
/// </summary>
public record SiblingRankDto(Guid StudentId, int Rank, int HouseholdSize);
