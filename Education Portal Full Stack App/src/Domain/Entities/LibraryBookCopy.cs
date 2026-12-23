using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One physical copy of a library title, found by its barcode (EDP-67, the table <c>LibraryBookCopies</c>). The barcode is unique
/// per campus. A copy that is lost or damaged is written off with a reason (<see cref="WriteOffReason"/>) by the Principal.
/// </summary>
public class LibraryBookCopy : BaseAuditableEntity, ITenantOwned
{
    public const int BarcodeMaxLength = 50;

    public const int ReasonMaxLength = 500;

    private LibraryBookCopy()
    {
        // For EF Core.
        Barcode = string.Empty;
    }

    private LibraryBookCopy(int schoolId, int campusId, int libraryBookId, string barcode)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        LibraryBookId = libraryBookId;
        Barcode = barcode;
        Status = LibraryCopyStatus.Available;
    }

    /// <summary>Adds a copy of a title. The barcode is required, trimmed and up to 50 characters.</summary>
    public static LibraryBookCopy Add(int schoolId, int campusId, int libraryBookId, string barcode)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(libraryBookId);
        ArgumentException.ThrowIfNullOrWhiteSpace(barcode);
        var clean = barcode.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(clean.Length, BarcodeMaxLength, nameof(barcode));

        return new LibraryBookCopy(schoolId, campusId, libraryBookId, clean);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int LibraryBookId { get; private set; }

    public string Barcode { get; private set; }

    public LibraryCopyStatus Status { get; private set; }

    /// <summary>Why the copy was written off. Set only for a lost or damaged copy.</summary>
    public string? WriteOffReason { get; private set; }

    /// <summary>Lends the copy out. Only an available copy can be issued.</summary>
    public void Issue()
    {
        if (Status != LibraryCopyStatus.Available)
        {
            throw new InvalidOperationException("Only an available copy can be issued.");
        }

        Status = LibraryCopyStatus.Issued;
    }

    /// <summary>Takes the copy back on the shelf. Refused for a written-off copy.</summary>
    public void Return()
    {
        if (Status != LibraryCopyStatus.Issued)
        {
            throw new InvalidOperationException("Only an issued copy can be returned.");
        }

        Status = LibraryCopyStatus.Available;
    }

    /// <summary>Writes the copy off as lost or damaged, with the Principal's reason. Refused while it is on loan.</summary>
    public void WriteOff(LibraryCopyStatus status, string reason)
    {
        if (status is not (LibraryCopyStatus.Lost or LibraryCopyStatus.Damaged))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "A copy is written off as lost or damaged.");
        }

        if (Status == LibraryCopyStatus.Issued)
        {
            throw new InvalidOperationException("A copy on loan cannot be written off.");
        }

        SetWriteOff(status, reason);
    }

    /// <summary>
    /// Writes a copy off as lost while it is on loan, when the borrower has reported it lost (EDP-67). The open loan is closed with
    /// <see cref="LibraryLoan.MarkLost"/> in the same save. Refused unless the copy is on loan.
    /// </summary>
    public void WriteOffOnLoan(string reason)
    {
        if (Status != LibraryCopyStatus.Issued)
        {
            throw new InvalidOperationException("Only a copy on loan is written off through its loan.");
        }

        SetWriteOff(LibraryCopyStatus.Lost, reason);
    }

    private void SetWriteOff(LibraryCopyStatus status, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var clean = reason.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(clean.Length, ReasonMaxLength, nameof(reason));

        Status = status;
        WriteOffReason = clean;
    }
}
