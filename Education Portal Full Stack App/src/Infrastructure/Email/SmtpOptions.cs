namespace EducationPortal.Infrastructure.Email;

/// <summary>
/// The SMTP server outgoing email is sent through (<c>Email:Smtp</c>). The password is not configuration: it is read from the
/// secret store under <see cref="PasswordSecretName"/>. With no <see cref="Host"/> nothing is sent, and every message fails
/// its attempts and becomes a dead letter, which keeps the failure visible.
/// </summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Email:Smtp";

    /// <summary>The name of the platform secret that holds the SMTP password.</summary>
    public const string PasswordSecretName = "smtp-password";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    /// <summary>Whether the connection upgrades to TLS (STARTTLS). It is on unless a local test server needs it off.</summary>
    public bool UseTls { get; set; } = true;

    public string UserName { get; set; } = string.Empty;

    public string FromAddress { get; set; } = string.Empty;
}
