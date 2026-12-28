using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Common.Exceptions;

/// <summary>
/// A write dated on or before the cutoff of its period lock, with no active temporary unlock (EDP-6). The API answers 422
/// with the stable code <see cref="ErrorCode"/> and names the section and its cutoff date.
/// </summary>
public class DataLockViolationException : Exception
{
    public const string ErrorCode = "DATA_LOCK_VIOLATION";

    public DataLockViolationException(DataLockSection section, DateOnly cutoffDate)
        : base("The period is closed for this section.")
    {
        Section = section;
        CutoffDate = cutoffDate;
    }

    public DataLockSection Section { get; }

    public DateOnly CutoffDate { get; }
}
