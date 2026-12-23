namespace EducationPortal.Domain.Enums;

/// <summary>
/// How an open library loan stands on a day (EDP-67): <c>Issued</c> while it is within its loan period, <c>Overdue</c> after its due
/// date. Only open loans carry it. The numbers are fixed; never reuse one.
/// </summary>
public enum LibraryLoanStatus
{
    Issued = 1,

    Overdue = 2,
}
