namespace EducationPortal.Domain.Enums;

/// <summary>
/// How an outbox message is delivered: in the recipient's notification inbox, or by email. WhatsApp and SMS wait for T-011.2
/// (subprocessor review). Stored as a number with a lookup table; sent over the API by name.
/// </summary>
public enum OutboxChannel
{
    Email = 1,

    InApp = 2,
}
