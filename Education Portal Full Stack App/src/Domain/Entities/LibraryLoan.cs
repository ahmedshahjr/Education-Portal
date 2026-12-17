using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One loan of a copy to a student or staff member (EDP-67, the table <c>LibraryLoans</c>). It is kept after the return as the history
/// of the copy. While <see cref="ReturnDate"/> is empty the loan is open, and an open loan of a person past its due date blocks
/// their next loan and their exit clearance. The fine is computed on return and capped (<see cref="LibraryRules"/>).
/// </summary>
public class LibraryLoan : BaseAuditableEntity, ITenantOwned
{
    private LibraryLoan()
    {
        // For EF Core.
    }

    private LibraryLoan(int schoolId, int campusId, int copyId, int borrowerUserDetailsId, LibraryBorrowerType borrowerType, DateOnly issueDate)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        CopyId = copyId;
        BorrowerUserDetailsId = borrowerUserDetailsId;
        BorrowerType = borrowerType;
        IssueDate = issueDate;
        DueDate = issueDate.AddDays(LibraryRules.LoanDays);
    }

    /// <summary>Opens a loan on the day of issue, due after <see cref="LibraryRules.LoanDays"/> days.</summary>
    public static LibraryLoan Open(int schoolId, int campusId, int copyId, int borrowerUserDetailsId, LibraryBorrowerType borrowerType, DateOnly issueDate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(copyId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(borrowerUserDetailsId);
        if (!Enum.IsDefined(borrowerType))
        {
            throw new ArgumentOutOfRangeException(nameof(borrowerType), borrowerType, "Unknown borrower type.");
        }

        return new LibraryLoan(schoolId, campusId, copyId, borrowerUserDetailsId, borrowerType, issueDate);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int CopyId { get; private set; }

    public int BorrowerUserDetailsId { get; private set; }

    public LibraryBorrowerType BorrowerType { get; private set; }

    public DateOnly IssueDate { get; private set; }

    public DateOnly DueDate { get; private set; }

    /// <summary>When the copy came back. <c>null</c> while the loan is open.</summary>
    public DateOnly? ReturnDate { get; private set; }

    /// <summary>The overdue fine charged on return, capped. Zero when returned on time.</summary>
    public decimal FineAmount { get; private set; }

    public bool IsOpen => ReturnDate is null;

    /// <summary>Whether the open loan is past its due date on <paramref name="today"/>.</summary>
    public bool IsOverdueOn(DateOnly today) => IsOpen && today > DueDate;

    /// <summary>Closes the loan and computes the fine. Refused once closed; a return cannot be before the issue date.</summary>
    public void Return(DateOnly returnDate)
    {
        if (ReturnDate is not null)
        {
            throw new InvalidOperationException("A loan is already returned.");
        }

        if (returnDate < IssueDate)
        {
            throw new ArgumentException("A copy cannot come back before it was issued.", nameof(returnDate));
        }

        ReturnDate = returnDate;
        FineAmount = LibraryRules.FineFor(DueDate, returnDate);
    }
}
