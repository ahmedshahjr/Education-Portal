namespace EducationPortal.Domain.Enums;

/// <summary>
/// How an outbox message is delivered: in the recipient's notification inbox, by email, by WhatsApp (Cloud API) or by SMS
/// (T-011.2). WhatsApp fails over to SMS, and SMS fails over to the inbox (see <c>DispatchOutboxCommandHandler</c>). Stored as a
/// number with a lookup table; sent over the API by name.
/// </summary>
public enum OutboxChannel
{
    Email = 1,

    InApp = 2,

    WhatsApp = 3,

    Sms = 4,
}
