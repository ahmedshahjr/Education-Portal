namespace EducationPortal.Application.Common.Exceptions;

/// <summary>
/// A service the request needs, such as the secret store or the malware scanner, is not configured or cannot be reached
/// (EDP-112, EDP-113). The request is refused and nothing is stored. The message is for the log only and names the setting
/// to check, never a value (SEC-SECRET-01).
/// </summary>
public sealed class ServiceUnavailableException(string message, Exception? innerException = null) : Exception(message, innerException)
{
    public const string ErrorCode = "SERVICE_UNAVAILABLE";
}
