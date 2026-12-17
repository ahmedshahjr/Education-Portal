using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Common.Exceptions;

/// <summary>
/// An uploaded licence lease that failed verification (EDP-21). The API answers 422 with the stable code
/// <see cref="ErrorCode"/> and the reason name.
/// </summary>
public class LicenseLeaseRejectedException : Exception
{
    public const string ErrorCode = "LICENSE_LEASE_REJECTED";

    public LicenseLeaseRejectedException(LicenseLeaseRejectReason reason)
        : base("The licence lease was refused.")
    {
        Reason = reason;
    }

    public LicenseLeaseRejectReason Reason { get; }
}
