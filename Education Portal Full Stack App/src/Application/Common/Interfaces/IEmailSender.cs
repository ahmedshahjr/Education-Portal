namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// Sends one plain-text email. An implementation throws when the message cannot be sent. Its error must never contain the
/// address or the body (no personal data in errors or logs).
/// </summary>
public interface IEmailSender
{
    Task SendAsync(string toAddress, string subject, string? body, CancellationToken cancellationToken);
}
