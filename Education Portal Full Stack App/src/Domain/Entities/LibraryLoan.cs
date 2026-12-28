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

    private LibraryLoan(int schoolId, int campusId, int copyId, int borrowerUserDetailsId, LibraryBorrowerType borrowerType, DateOnly issueDate, int loanDays)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        CopyId = copyId;
        BorrowerUserDetailsId = borrowerUserDetailsId;
        BorrowerType = borrowerType;
        IssueDate = issueDate;
        DueDate = issueDate.AddDays(loanDays);
    }

    /// <summary>Opens a loan on the day of issue, due after the school's loan period.</summary>
    public static LibraryLoan Open(int schoolId, int campusId, int copyId, int borrowerUserDetailsId, LibraryBorrowerType borrowerType, DateOnly issueDate, int loanDays)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(copyId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(borrowerUserDetailsId);
        ArgumentOutOfRangeException.ThrowIfLessThan(loanDays, 1);
        if (!Enum.IsDefined(borrowerType))
        {
            throw new ArgumentOutOfRangeException(nameof(borrowerType), borrowerType, "Unknown borrower type.");
        }

        return new LibraryLoan(schoolId, campusId, copyId, borrowerUserDetailsId, borrowerType, issueDate, loanDays);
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

    /// <summary>The day the overdue fine was paid at the counter, or null while it is unpaid (EDP-20).</summary>
    public DateOnly? FinePaidOn { get; private set; }

    /// <summary>The day the borrower reported the copy lost (EDP-67). Null unless the loan was closed as lost.</summary>
    public DateOnly? LostOn { get; private set; }

    public bool IsOpen => ReturnDate is null;

    /// <summary>
    /// Closes an open loan as lost. The charge is the copy's replacement cost, held in <see cref="FineAmount"/> and then posted or
    /// settled like a fine. Refused once closed, before the issue date, or for a negative cost.
    /// </summary>
    public void MarkLost(DateOnly lostOn, decimal replacementCost)
    {
        if (ReturnDate is not null)
        {
            throw new InvalidOperationException("A loan is already returned.");
        }

        if (lostOn < IssueDate)
        {
            throw new ArgumentException("A copy cannot be lost before it was issued.", nameof(lostOn));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(replacementCost);
        ReturnDate = lostOn;
        LostOn = lostOn;
        FineAmount = replacementCost;
    }

    /// <summary>Whether the open loan is past its due date on <paramref name="today"/>.</summary>
    public bool IsOverdueOn(DateOnly today) => IsOpen && today > DueDate;

    /// <summary>Closes the loan and computes the fine. Refused once closed; a return cannot be before the issue date.</summary>
    public void Return(DateOnly returnDate, decimal dailyFine, decimal fineCap)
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
        FineAmount = LibraryRules.FineFor(DueDate, returnDate, dailyFine, fineCap);
    }

    /// <summary>The fee invoice the fine was posted to, when the Fees module took it (EDP-11). Null while the fine is paid at the counter.</summary>
    public int? FeeInvoiceId { get; private set; }

    public FeeInvoice? FeeInvoice { get; private set; }

    /// <summary>Posts the fine of a returned loan to the borrower's fee invoice, once. Refused while the loan is open or the fine is paid or posted.</summary>
    public void PostFineToFees(FeeInvoice invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        if (IsOpen)
        {
            throw new InvalidOperationException("A loan must be returned before its fine is posted.");
        }

        if (FineAmount <= 0m)
        {
            throw new InvalidOperationException("No fine is due on this loan.");
        }

        if (FeeInvoice is not null || FeeInvoiceId is not null || FinePaidOn is not null)
        {
            throw new InvalidOperationException("This fine is already posted or paid.");
        }

        FeeInvoice = invoice;
    }

    /// <summary>Records that the fine on a returned loan was paid at the counter. Refused while the loan is open, when no fine is due, or when it is already paid.</summary>
    public void SettleFine(DateOnly paidOn)
    {
        if (IsOpen)
        {
            throw new InvalidOperationException("A loan must be returned before its fine is settled.");
        }

        if (FeeInvoice is not null || FeeInvoiceId is not null)
        {
            throw new InvalidOperationException("This fine is paid through the student's fees.");
        }

        if (FineAmount <= 0m)
        {
            throw new InvalidOperationException("No fine is due on this loan.");
        }

        if (FinePaidOn is not null)
        {
            throw new InvalidOperationException("The fine on this loan is already settled.");
        }

        if (paidOn < ReturnDate)
        {
            throw new ArgumentException("A fine cannot be settled before the copy came back.", nameof(paidOn));
        }

        FinePaidOn = paidOn;
    }
}
