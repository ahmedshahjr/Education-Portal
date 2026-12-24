namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// Sends one SMS to a phone number through the regional provider of the school's country (T-011.2). Which provider serves
/// which country waits for the subprocessor review, so until then the default implementation fails closed. It throws when the
/// message cannot be sent, and the error never contains the number or the body.
/// </summary>
public interface ISmsSender
{
    Task SendAsync(string toPhoneE164, string subject, string? body, CancellationToken cancellationToken);
}
