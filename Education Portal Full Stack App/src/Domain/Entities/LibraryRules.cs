namespace EducationPortal.Domain.Entities;

/// <summary>
/// The circulation defaults of the library (EDP-67): loan limits per borrower type, the loan period and the daily overdue fine with
/// its cap. The amounts are in the campus currency. These are the defaults named in the ticket; a per-school setting is not built yet.
/// </summary>
public static class LibraryRules
{
    public const int MaxStudentLoans = 2;

    public const int MaxStaffLoans = 5;

    public const int LoanDays = 14;

    /// <summary>The overdue fine per late day, in the campus currency.</summary>
    public const decimal DailyFine = 1m;

    /// <summary>The most a single loan can be fined, in the campus currency.</summary>
    public const decimal FineCap = 20m;

    /// <summary>The loan limit of a borrower type.</summary>
    public static int MaxLoansFor(Domain.Enums.LibraryBorrowerType type) =>
        type == Domain.Enums.LibraryBorrowerType.Student ? MaxStudentLoans : MaxStaffLoans;

    /// <summary>The fine for a return, capped. Zero when the copy comes back on or before the due date.</summary>
    public static decimal FineFor(DateOnly dueDate, DateOnly returnDate)
    {
        var lateDays = returnDate.DayNumber - dueDate.DayNumber;
        return lateDays <= 0 ? 0m : Math.Min(lateDays * DailyFine, FineCap);
    }
}
