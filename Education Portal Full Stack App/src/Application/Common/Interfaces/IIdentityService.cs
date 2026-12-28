using EducationPortal.Application.Common.Models;

namespace EducationPortal.Application.Common.Interfaces;

public interface IIdentityService
{
    Task<string?> GetUserNameAsync(string userId);

    /// <summary>The email address of an account, or null when it has none. Read when a message is sent, never stored in the outbox.</summary>
    Task<string?> GetEmailAsync(string userId);

    Task<bool> IsInRoleAsync(string userId, string role);

    Task<bool> AuthorizeAsync(string userId, string policyName);

    Task<(Result Result, string UserId)> CreateUserAsync(int schoolId, string userName, string password);

    Task<Result> DeleteUserAsync(string userId);

    /// <summary>True when any account, in any school, already uses the email (emails are unique platform-wide).</summary>
    Task<bool> IsEmailTakenAsync(string email);

    /// <summary>
    /// Creates a school's administrator, checked against the password policy. With <paramref name="mustChangePassword"/>
    /// (the default) the password is a one-time password and the account must replace it before it can do anything else;
    /// without it the administrator chose the password themselves (self-service registration).
    /// </summary>
    Task<(Result Result, string UserId)> CreateSchoolAdministratorAsync(int schoolId, string email, string password, bool mustChangePassword = true);

    /// <summary>
    /// Creates the login account of a person of the school, linked to the person's record, with a one-time password the
    /// person must replace on first sign-in. The account gets no role here; roles are assigned separately.
    /// </summary>
    Task<(Result Result, string UserId)> CreatePersonAccountAsync(int schoolId, int userDetailsId, string email, string oneTimePassword);

    /// <summary>The login account of a person of the school, or null when the person has none.</summary>
    Task<string?> FindAccountIdOfPersonAsync(int schoolId, int userDetailsId);

    /// <summary>
    /// Ends every session of the person's account (EDP-54): a new security stamp makes their cookies invalid on the next request.
    /// Does nothing when the person has no account.
    /// </summary>
    Task RevokeSessionsOfPersonAsync(int schoolId, int userDetailsId);

    /// <summary>
    /// Closes the accounts of a removed person (SEC-AUTHN-08): they are locked for good and their sessions end on the next
    /// request. Does nothing when the person has no account.
    /// </summary>
    Task DisableAccountsOfPersonAsync(int schoolId, int userDetailsId);

    /// <summary>
    /// The login accounts of the school that belong to the given people, or every account of the school when
    /// <paramref name="personIds"/> is null. Accounts with no person record are only returned for null.
    /// </summary>
    Task<IReadOnlyList<string>> FindAccountIdsAsync(int schoolId, IReadOnlyCollection<int>? personIds);

    /// <summary>The person a login account belongs to, or null when the account is not a person's.</summary>
    Task<int?> FindPersonIdOfAccountAsync(string userId);

    /// <summary>
    /// Replaces the user's password after checking the current one, ends the one-time-password block, ends their other
    /// sessions (new security stamp) and renews the current one (SEC-AUTHN-07).
    /// </summary>
    Task<Result> ChangePasswordAsync(string userId, string currentPassword, string newPassword);

    /// <summary>
    /// Checks the password and, when it matches, signs the user in with the session cookie. Failed
    /// attempts count towards lockout (SEC-AUTHN-05). An account of another school than
    /// <paramref name="schoolId"/> (the school of the request's domain) is refused like a wrong password,
    /// without counting towards its lockout. The one exception is a request on the master tenant's domain
    /// (<paramref name="hostIsMaster"/>): an account of an active school that has no domain of its own may sign in there, and its
    /// session is marked so that it acts as its own school.
    /// </summary>
    /// <remarks>The identifier is an email, or an E.164 phone number of a person of the school (EDP-51).</remarks>
    Task<PasswordSignInResult> PasswordSignInAsync(int schoolId, bool hostIsMaster, string identifier, string password);

    /// <summary>
    /// The account of the school that a password-reset identifier (an email or an E.164 phone) names, with the address to
    /// send the link to. Null when no account of this school matches, so a reset cannot reach another school's account (EDP-51).
    /// </summary>
    Task<PasswordResetAccount?> FindPasswordResetAccountAsync(int schoolId, bool hostIsMaster, string identifier);

    /// <summary>A single-use reset token for the account, valid for a short time (ADR-004).</summary>
    Task<string> GeneratePasswordResetTokenAsync(string userId);

    /// <summary>True when the token is a current reset token of the account (it ends when the password changes).</summary>
    Task<bool> IsPasswordResetTokenValidAsync(string userId, string token);

    /// <summary>
    /// Sets the new password with a valid reset token, checked against the password policy. Ends every session of the
    /// account (SEC-AUTHN-07), clears its failed attempts and ends any one-time-password block.
    /// </summary>
    Task<Result> ResetPasswordAsync(string userId, string token, string newPassword);

    /// <summary>
    /// Signs the user out and ends every session they have, not only the current browser's (SEC-AUTHN-07).
    /// </summary>
    Task SignOutAsync(string userId);

    Task<CurrentUserDto?> GetCurrentUserAsync(string userId);

    /// <summary>Saves the user's language on their account, so it follows them to other devices.</summary>
    Task<Result> SetPreferredLanguageAsync(string userId, string language);
}
