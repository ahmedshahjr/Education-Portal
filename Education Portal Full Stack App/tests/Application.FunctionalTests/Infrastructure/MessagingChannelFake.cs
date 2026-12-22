using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Application.FunctionalTests.Infrastructure;

/// <summary>
/// The WhatsApp and SMS senders in the test host (T-011.2). No message leaves the test host: each channel's outcome is set
/// by the test, so the dispatcher's failover can be checked end to end.
/// </summary>
public sealed class MessagingChannelFake : IWhatsAppSender, ISmsSender
{
    public enum Outcome
    {
        Sent,
        Throttled,
        Fails,
    }

    public static Outcome WhatsApp { get; set; } = Outcome.Sent;

    public static Outcome Sms { get; set; } = Outcome.Sent;

    public static void Reset()
    {
        WhatsApp = Outcome.Sent;
        Sms = Outcome.Sent;
    }

    Task IWhatsAppSender.SendAsync(string toPhoneE164, string subject, string? body, CancellationToken cancellationToken) =>
        Attempt(WhatsApp, "WhatsApp");

    Task ISmsSender.SendAsync(string toPhoneE164, string subject, string? body, CancellationToken cancellationToken) =>
        Attempt(Sms, "SMS");

    private static Task Attempt(Outcome outcome, string channel)
    {
        if (outcome == Outcome.Throttled)
        {
            throw new ChannelThrottledException(channel);
        }

        if (outcome == Outcome.Fails)
        {
            throw new HttpRequestException($"The {channel} provider failed.");
        }

        return Task.CompletedTask;
    }
}
