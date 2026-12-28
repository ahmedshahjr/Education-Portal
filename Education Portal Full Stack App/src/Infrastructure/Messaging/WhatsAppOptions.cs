namespace EducationPortal.Infrastructure.Messaging;

/// <summary>
/// The WhatsApp Business Cloud API the outbox sends through (<c>Messaging:WhatsApp</c>). The access token is not configuration:
/// it is read from the secret store under <see cref="AccessTokenSecretName"/>. With no <see cref="PhoneNumberId"/> or
/// <see cref="TemplateName"/> nothing is sent, and the messages fail over (fail closed).
/// </summary>
public sealed class WhatsAppOptions
{
    public const string SectionName = "Messaging:WhatsApp";

    /// <summary>The name of the platform secret that holds the Cloud API access token.</summary>
    public const string AccessTokenSecretName = "whatsapp-access-token";

    public string BaseUrl { get; set; } = "https://graph.facebook.com";

    public string ApiVersion { get; set; } = "v21.0";

    /// <summary>The sending phone number's id in the Meta app (not the phone number itself).</summary>
    public string PhoneNumberId { get; set; } = string.Empty;

    /// <summary>The approved message template. It carries two body parameters: the subject and the body.</summary>
    public string TemplateName { get; set; } = string.Empty;

    /// <summary>The template's language code (<c>en</c>, <c>ar</c>, <c>ur</c>). Each language has its own approved template.</summary>
    public string TemplateLanguage { get; set; } = "en";
}
