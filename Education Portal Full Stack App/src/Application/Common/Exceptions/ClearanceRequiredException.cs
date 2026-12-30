using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Common.Exceptions;

/// <summary>
/// A gated duty needs a verified clearance that has not expired, and the staff member has none (EDP-53). The API answers 422
/// with the stable code <see cref="ErrorCode"/> and names the clearance type.
/// </summary>
public class ClearanceRequiredException : Exception
{
    public const string ErrorCode = "CLEARANCE_REQUIRED";

    public ClearanceRequiredException(ClearanceType type, string? field = null)
        : base("A verified clearance that has not expired is required for this duty.")
    {
        Type = type;
        Field = field;
    }

    public ClearanceType Type { get; }

    /// <summary>The request field that names the person, when one request assigns more than one (a vehicle's driver and conductor).</summary>
    public string? Field { get; }
}
