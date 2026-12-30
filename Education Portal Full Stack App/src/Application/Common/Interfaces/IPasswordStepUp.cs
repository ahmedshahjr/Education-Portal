namespace EducationPortal.Application.Common.Interfaces;

public interface IPasswordStepUp
{
    /// <summary>
    /// Whether the password is the account's own. A wrong one counts towards lockout, and a locked account is refused, so a
    /// borrowed session cannot be used to guess it (SEC-AUTHN-05).
    /// </summary>
    Task<bool> ConfirmAsync(string userId, string password);
}
