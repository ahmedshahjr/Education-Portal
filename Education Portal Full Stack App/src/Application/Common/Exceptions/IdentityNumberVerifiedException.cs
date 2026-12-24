namespace EducationPortal.Application.Common.Exceptions;

/// <summary>
/// A verified identity number is read-only. Only a school administrator or the Principal may change it, and only with a
/// reason (EDP-27). Any other caller is refused with 409 Conflict and the code <see cref="ErrorCode"/>.
/// </summary>
public class IdentityNumberVerifiedException : Exception
{
    public const string ErrorCode = "IDENTITY_NUMBER_VERIFIED";

    public IdentityNumberVerifiedException()
        : base("The identity number is verified and cannot be changed.")
    {
    }
}
