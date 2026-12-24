namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// Sends one message to a phone number by WhatsApp Business Cloud API (T-011.2). It throws
/// <see cref="ChannelThrottledException"/> when the provider throttles (HTTP 429), so the dispatcher can fail over at once.
/// Any other failure is an ordinary exception. The error never contains the number or the body (no personal data in logs).
/// </summary>
public interface IWhatsAppSender
{
    Task SendAsync(string toPhoneE164, string subject, string? body, CancellationToken cancellationToken);
}
