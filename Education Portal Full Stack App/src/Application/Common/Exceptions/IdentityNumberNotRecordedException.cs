namespace EducationPortal.Application.Common.Exceptions;

/// <summary>
/// The person has no identity number to reveal (EDP-27). It is a 404 with the stable code <see cref="ErrorCode"/>, so the
/// client can tell "no number on file" from "no such person". The message names no value.
/// </summary>
public class IdentityNumberNotRecordedException : Exception
{
    public const string ErrorCode = "IDENTITY_NUMBER_NOT_RECORDED";

    public IdentityNumberNotRecordedException() : base("The person has no identity number recorded.")
    {
    }
}
