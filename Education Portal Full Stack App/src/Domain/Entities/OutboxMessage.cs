using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A message waiting to be delivered to one account (the table <c>OutboxMessages</c>, T-011.1). It is written in the same save
/// as the action that causes it, so a broadcast and its messages are stored together or not at all. The dispatcher sends
/// due messages, retries failures with backoff and moves the rest to dead letter. Owned by its school (<c>SchoolId</c>).
/// <c>SourceKey</c> names what caused the message (for example a broadcast), and the unique index on (school, recipient,
/// channel, source) makes a repeated enqueue add nothing.
/// </summary>
public class OutboxMessage : BaseAuditableEntity, ITenantOwned
{
    public const int RecipientMaxLength = 450;
    public const int SubjectMaxLength = 200;
    public const int BodyMaxLength = 2000;
    public const int SourceKeyMaxLength = 100;
    public const int ErrorMaxLength = 200;

    /// <summary>How many attempts a message gets before it becomes a dead letter.</summary>
    public const int MaxAttempts = 3;

    private OutboxMessage()
    {
        // For EF Core.
    }

    private OutboxMessage(int schoolId, int? campusId, string recipientAccountId, OutboxChannel channel, string subject, string? body, string sourceKey, DateTimeOffset queuedAt, EventAudience? audience)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        RecipientAccountId = recipientAccountId;
        Channel = channel;
        Subject = subject;
        Body = body;
        SourceKey = sourceKey;
        Audience = audience;
        Status = OutboxStatus.Queued;
        NextAttemptAt = queuedAt;
    }

    /// <summary>
    /// Queues a message for one account. Times are stored in UTC. <paramref name="audience"/> is the audience of a broadcast
    /// (the list of broadcasts shows it); other messages leave it null. <paramref name="campusId"/> is the campus the message
    /// is about, when the sender knows one; a school-wide message (a broadcast) leaves it null.
    /// </summary>
    public static OutboxMessage Queue(int schoolId, string recipientAccountId, OutboxChannel channel, string subject, string? body, string sourceKey, DateTimeOffset queuedAt, EventAudience? audience = null, int? campusId = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        if (campusId is not null)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId.Value);
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(recipientAccountId);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(recipientAccountId.Length, RecipientMaxLength, nameof(recipientAccountId));
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(subject.Length, SubjectMaxLength, nameof(subject));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(body?.Length ?? 0, BodyMaxLength, nameof(body));
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceKey);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sourceKey.Length, SourceKeyMaxLength, nameof(sourceKey));
        if (!Enum.IsDefined(channel))
        {
            throw new ArgumentOutOfRangeException(nameof(channel), channel, "Not a channel.");
        }

        if (audience is not null && !Enum.IsDefined(audience.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(audience), audience, "Not an audience.");
        }

        return new OutboxMessage(schoolId, campusId, recipientAccountId, channel, subject.Trim(), string.IsNullOrWhiteSpace(body) ? null : body.Trim(), sourceKey, queuedAt.ToUniversalTime(), audience);
    }

    /// <summary>The wait before the next attempt after a failure: 2 minutes after the first, 4 after the second.</summary>
    public static TimeSpan BackoffAfter(int attempts) => TimeSpan.FromMinutes(Math.Pow(2, attempts));

    /// <summary>True when the dispatcher should try to send this message at <paramref name="now"/>.</summary>
    public bool IsDue(DateTimeOffset now) => (Status is OutboxStatus.Queued or OutboxStatus.Retrying) && NextAttemptAt <= now;

    /// <summary>
    /// Marks the message sent. <paramref name="deliveredVia"/> is the channel that actually carried it when that is not
    /// <see cref="Channel"/> (a WhatsApp message sent by SMS, or an SMS that fell back to the inbox); null means the channel asked for.
    /// </summary>
    public void MarkSent(DateTimeOffset sentAt, OutboxChannel? deliveredVia = null)
    {
        Status = OutboxStatus.Sent;
        SentAt = sentAt.ToUniversalTime();
        DeliveredVia = deliveredVia ?? Channel;
        LastError = null;
    }

    /// <summary>
    /// Records a failed attempt. <paramref name="error"/> is a short code with no personal data (never an address, a body or
    /// a server message). The last allowed attempt makes it a dead letter.
    /// </summary>
    public void RecordFailure(string error, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        var utc = at.ToUniversalTime();

        Attempts++;
        LastError = Truncate(error);
        if (Attempts >= MaxAttempts)
        {
            MoveToDeadLetter(utc);
            return;
        }

        Status = OutboxStatus.Retrying;
        NextAttemptAt = utc + BackoffAfter(Attempts);
    }

    /// <summary>Moves the message straight to dead letter, for a failure no retry can fix (for example, no address).</summary>
    public void DeadLetter(string error, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        Attempts++;
        LastError = Truncate(error);
        MoveToDeadLetter(at.ToUniversalTime());
    }

    /// <summary>Puts a dead letter back in the queue with its attempts reset. Any other status is refused.</summary>
    public void Requeue(DateTimeOffset at)
    {
        if (Status != OutboxStatus.DeadLetter)
        {
            throw new InvalidOperationException("Only a dead letter can be retried.");
        }

        Status = OutboxStatus.Queued;
        Attempts = 0;
        NextAttemptAt = at.ToUniversalTime();
        DeadLetteredAt = null;
        LastError = null;
    }

    public int SchoolId { get; private set; }

    /// <summary>The campus the message is about; null for a school-wide message and for messages whose sender knows no single campus.</summary>
    public int? CampusId { get; private set; }

    public string RecipientAccountId { get; private set; } = string.Empty;

    public OutboxChannel Channel { get; private set; }

    public string Subject { get; private set; } = string.Empty;

    public string? Body { get; private set; }

    public string SourceKey { get; private set; } = string.Empty;

    /// <summary>The audience of the broadcast this message belongs to; null for other messages and for broadcasts queued before it was stored.</summary>
    public EventAudience? Audience { get; private set; }

    public OutboxStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public DateTimeOffset NextAttemptAt { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    /// <summary>The channel that carried a sent message, which differs from <see cref="Channel"/> after a failover.</summary>
    public OutboxChannel? DeliveredVia { get; private set; }

    public DateTimeOffset? DeadLetteredAt { get; private set; }

    public string? LastError { get; private set; }

    private void MoveToDeadLetter(DateTimeOffset at)
    {
        Status = OutboxStatus.DeadLetter;
        DeadLetteredAt = at;
        NextAttemptAt = at;
    }

    private static string Truncate(string error) => error.Length <= ErrorMaxLength ? error : error[..ErrorMaxLength];
}
