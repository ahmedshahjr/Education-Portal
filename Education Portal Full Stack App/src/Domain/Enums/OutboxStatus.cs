namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where an outbox message is in its delivery. A failed attempt moves it to <see cref="Retrying"/> with a backoff; after the
/// last attempt it is a <see cref="DeadLetter"/> until someone retries it. Stored as a number with a lookup table.
/// </summary>
public enum OutboxStatus
{
    Queued = 1,

    Retrying = 2,

    Sent = 3,

    DeadLetter = 4,
}
