using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Common.Exceptions;

/// <summary>
/// An operational write on an offline school whose licence lease is missing, expired or rolled back (EDP-21, Read-Only
/// Restricted Mode). The API answers 403 with the stable code <see cref="ErrorCode"/> and the status name.
/// </summary>
public class LicenseRestrictedException : Exception
{
    public const string ErrorCode = "LICENSE_RESTRICTED";

    public LicenseRestrictedException(LicenseStatus status)
        : base("The school is in read-only mode until a valid licence lease is uploaded.")
    {
        Status = status;
    }

    public LicenseStatus Status { get; }
}
