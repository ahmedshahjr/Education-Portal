using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The amount of one fee head for one grade, in one campus and academic year (the table <c>FeeSchedules</c>, EDP-39). Billing
/// (EDP-41) reads it for each student of that grade. The currency is not stored here: it comes from the school's country.
/// A schedule changes future billing runs only.
/// </summary>
public class FeeSchedule : BaseAuditableEntity, ITenantOwned
{
    public const int AcademicYearMaxLength = 9;
    public const int MinDueDay = 1;
    public const int MaxDueDay = 28;

    private FeeSchedule()
    {
        // For EF Core.
        AcademicYear = string.Empty;
    }

    /// <summary>Creates a schedule. The amounts are not negative, the due day is 1 to 28 and the sibling discount is 0 to 100 per cent.</summary>
    public static FeeSchedule Create(int schoolId, int campusId, string academicYear, ClassLevel level, int feeHeadId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(feeHeadId);
        if (!Enum.IsDefined(level))
        {
            throw new ArgumentOutOfRangeException(nameof(level));
        }

        var schedule = new FeeSchedule { SchoolId = schoolId, CampusId = campusId, Level = level, FeeHeadId = feeHeadId, AcademicYear = string.Empty };
        schedule.Change(academicYear, 0m, 1, 0m, 0m, 0m);
        return schedule;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    /// <summary>For example <c>2026-27</c>.</summary>
    public string AcademicYear { get; private set; }

    public ClassLevel Level { get; private set; }

    public int FeeHeadId { get; private set; }

    /// <summary>The amount per billing period, in the school's currency.</summary>
    public decimal Amount { get; private set; }

    /// <summary>The day of the month the fee is due, 1 to 28.</summary>
    public int DueDay { get; private set; }

    /// <summary>The fine per day overdue (EDP-41 caps the total).</summary>
    public decimal LateFeePerDay { get; private set; }

    /// <summary>The most a late fine can add for this fee. Zero means no cap.</summary>
    public decimal LateFeeCap { get; private set; }

    /// <summary>The discount per sibling rank, in per cent (0 to 100).</summary>
    public decimal SiblingDiscountPercent { get; private set; }

    /// <summary>Changes the amounts, due day, fines and discount. Refused when a value is out of range.</summary>
    public void Change(string academicYear, decimal amount, int dueDay, decimal lateFeePerDay, decimal lateFeeCap, decimal siblingDiscountPercent)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(academicYear);
        if (academicYear.Trim().Length > AcademicYearMaxLength)
        {
            throw new ArgumentException($"An academic year is at most {AcademicYearMaxLength} characters.", nameof(academicYear));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        ArgumentOutOfRangeException.ThrowIfNegative(lateFeePerDay);
        ArgumentOutOfRangeException.ThrowIfNegative(lateFeeCap);
        ArgumentOutOfRangeException.ThrowIfLessThan(dueDay, MinDueDay);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(dueDay, MaxDueDay);
        ArgumentOutOfRangeException.ThrowIfNegative(siblingDiscountPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(siblingDiscountPercent, 100m);

        AcademicYear = academicYear.Trim();
        Amount = amount;
        DueDay = dueDay;
        LateFeePerDay = lateFeePerDay;
        LateFeeCap = lateFeeCap;
        SiblingDiscountPercent = siblingDiscountPercent;
    }
}
