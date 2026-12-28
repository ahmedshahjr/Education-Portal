namespace EducationPortal.Application.Common.Exceptions;

/// <summary>A messaging provider refused the send because of its rate limit (HTTP 429). The dispatcher fails over at once.</summary>
public sealed class ChannelThrottledException : Exception
{
    public ChannelThrottledException(string channel)
        : base($"The {channel} provider is throttling sends.")
    {
    }
}
