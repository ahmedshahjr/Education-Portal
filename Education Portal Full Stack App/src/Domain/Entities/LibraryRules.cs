namespace EducationPortal.Domain.Entities;

/// <summary>
/// The default circulation rules of the library (EDP-67). A school's own rules are in <see cref="LibrarySettings"/>; these are the
/// values a school has until it changes them. The amounts are in the campus currency.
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

    /// <summary>The fine for a return, capped. Zero when the copy comes back on or before the due date.</summary>
    public static decimal FineFor(DateOnly dueDate, DateOnly returnDate, decimal dailyFine, decimal fineCap)
    {
        var lateDays = returnDate.DayNumber - dueDate.DayNumber;
        return lateDays <= 0 ? 0m : Math.Min(lateDays * dailyFine, fineCap);
    }
}
