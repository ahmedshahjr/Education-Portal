namespace EducationPortal.Domain.Enums;

/// <summary>
/// How an outbox message is delivered. Only email ships in this step; WhatsApp and SMS wait for T-011.2 (subprocessor
/// review). Stored as a number with a lookup table; sent over the API by name.
/// </summary>
public enum OutboxChannel
{
    Email = 1,
}
