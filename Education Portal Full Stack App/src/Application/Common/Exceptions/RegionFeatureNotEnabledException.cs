namespace EducationPortal.Application.Common.Exceptions;

/// <summary>
/// A write that uses a regional field or feature the school's country pack does not enable (EDP-5): for example a
/// Pakistani CNIC at a school in the UAE. It is a 403 like any forbidden request, with the stable code
/// <see cref="ErrorCode"/> and the name of the refused feature, so the client can tell a foreign field from a wrong value.
/// </summary>
public class RegionFeatureNotEnabledException : ForbiddenAccessException
{
    public const string ErrorCode = "REGION_FEATURE_NOT_ENABLED";

    public RegionFeatureNotEnabledException(string feature)
    {
        Feature = feature;
    }

    /// <summary>The name of the refused field, for example <c>Cnic</c>.</summary>
    public string Feature { get; }
}
