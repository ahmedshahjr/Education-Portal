namespace EducationPortal.Application.Common.Identity;

/// <summary>
/// The form of an identity number that a reader sees without the Unmask right (EDP-27): every character but the last
/// four is replaced with <c>*</c>. A number of four characters or fewer is fully hidden, so the mask never reveals more
/// than it has to. The masked value is stored when the number is written, so a list never decrypts a number just to hide it.
/// </summary>
public static class IdentityNumberMask
{
    /// <summary>How many characters at the end stay visible.</summary>
    public const int VisibleCharacters = 4;

    public static string Mask(string number)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);

        var trimmed = number.Trim();
        if (trimmed.Length <= VisibleCharacters)
        {
            return new string('*', trimmed.Length);
        }

        return new string('*', trimmed.Length - VisibleCharacters) + trimmed[^VisibleCharacters..];
    }
}
