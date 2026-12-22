using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Application.Users.Common;

/// <summary>
/// What a person may type to name their account: an email (it contains <c>@</c>) or an international phone number in
/// E.164 form (<c>+</c> then the country code). Sign-in and password reset check the same rule.
/// </summary>
public static class LoginIdentifier
{
    public static bool IsValid(string identifier)
    {
        var trimmed = identifier.Trim();
        return trimmed.Contains('@')
            ? ContactRules.IsValidEmail(trimmed)
            : ContactRules.NormalizeE164(trimmed) is not null;
    }
}
