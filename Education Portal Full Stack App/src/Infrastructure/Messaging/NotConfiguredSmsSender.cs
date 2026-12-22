using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Infrastructure.Messaging;

/// <summary>
/// The SMS sender until a regional provider is chosen for the school's country (the subprocessor review in EDP-49 comes first).
/// It sends nothing and fails closed, so an SMS fails over to the recipient's inbox.
/// </summary>
public sealed class NotConfiguredSmsSender : ISmsSender
{
    public Task SendAsync(string toPhoneE164, string subject, string? body, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("SMS is not configured.");
}
