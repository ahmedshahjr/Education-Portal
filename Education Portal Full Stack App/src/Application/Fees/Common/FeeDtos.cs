using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Common;

/// <summary>A fee head of the school (EDP-39).</summary>
public record FeeHeadDto(
    Guid Id,
    string Code,
    string Name,
    FeeTaxClassification TaxClassification,
    bool IsActive,
    Guid? LedgerAccountId,
    string? LedgerAccountCode);

/// <summary>A fee schedule: one fee head for one grade in one campus and year. <see cref="CurrencyCode"/> and <see cref="CurrencyDecimals"/> come from the school's country.</summary>
public record FeeScheduleDto(
    Guid Id,
    Guid CampusId,
    string AcademicYear,
    ClassLevel Level,
    Guid FeeHeadId,
    string FeeHeadCode,
    decimal Amount,
    string CurrencyCode,
    int CurrencyDecimals,
    int DueDay,
    decimal LateFeePerDay,
    decimal LateFeeCap,
    decimal SiblingDiscountPercent);
