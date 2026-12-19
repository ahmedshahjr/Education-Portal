using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The circulation rules of one school (EDP-20): loan limits per borrower type, the loan period and the overdue fine with its cap.
/// A school that never changed them uses <see cref="LibraryRules"/> defaults, returned by <see cref="Defaults"/> without a row. The
/// table <c>LibrarySettings</c> is tenant-owned, one row per school.
/// </summary>
public class LibrarySettings : BaseAuditableEntity, ITenantOwned
{
    public const int MaxLoanLimit = 50;

    public const int MaxLoanDays = 90;

    public const decimal MaxDailyFine = 1000m;

    public const decimal MaxFineCap = 10000m;

    private LibrarySettings()
    {
        // For EF Core.
    }

    private LibrarySettings(int schoolId)
    {
        SchoolId = schoolId;
        MaxStudentLoans = LibraryRules.MaxStudentLoans;
        MaxStaffLoans = LibraryRules.MaxStaffLoans;
        LoanDays = LibraryRules.LoanDays;
        DailyFine = LibraryRules.DailyFine;
        FineCap = LibraryRules.FineCap;
    }

    /// <summary>The school's rules when it has not changed them. Not saved; the first update creates the row.</summary>
    public static LibrarySettings Defaults(int schoolId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        return new LibrarySettings(schoolId);
    }

    public int SchoolId { get; private set; }

    public int MaxStudentLoans { get; private set; }

    public int MaxStaffLoans { get; private set; }

    public int LoanDays { get; private set; }

    /// <summary>The overdue fine per late day, in the campus currency.</summary>
    public decimal DailyFine { get; private set; }

    /// <summary>The most a single loan can be fined, in the campus currency.</summary>
    public decimal FineCap { get; private set; }

    /// <summary>The loan limit of a borrower type.</summary>
    public int MaxLoansFor(LibraryBorrowerType type) => type == LibraryBorrowerType.Student ? MaxStudentLoans : MaxStaffLoans;

    /// <summary>Replaces the rules. Each value is checked against its range; a negative fine or a zero loan period is refused.</summary>
    public void Update(int maxStudentLoans, int maxStaffLoans, int loanDays, decimal dailyFine, decimal fineCap)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStudentLoans, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxStudentLoans, MaxLoanLimit);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStaffLoans, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxStaffLoans, MaxLoanLimit);
        ArgumentOutOfRangeException.ThrowIfLessThan(loanDays, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(loanDays, MaxLoanDays);
        ArgumentOutOfRangeException.ThrowIfNegative(dailyFine);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(dailyFine, MaxDailyFine);
        ArgumentOutOfRangeException.ThrowIfNegative(fineCap);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(fineCap, MaxFineCap);

        MaxStudentLoans = maxStudentLoans;
        MaxStaffLoans = maxStaffLoans;
        LoanDays = loanDays;
        DailyFine = dailyFine;
        FineCap = fineCap;
    }
}
