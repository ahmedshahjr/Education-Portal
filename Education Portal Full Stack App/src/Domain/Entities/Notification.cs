using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A notification for one account of the school about a school event (the table <c>Notifications</c>). It belongs to its
/// recipient only; the title and text are copied from the event when it is created, so the user keeps what was sent (ADR-019).
/// </summary>
public class Notification : BaseAuditableEntity, ITenantOwned
{
    /// <summary>The length of an identity user id.</summary>
    public const int RecipientMaxLength = 450;

    /// <summary>The longest source key of a message the outbox delivered.</summary>
    public const int SourceKeyMaxLength = 100;

    private Notification()
    {
        // For EF Core.
    }

    private Notification(int schoolId, string recipientAccountId, string title, string? body, string sourceKey)
    {
        SchoolId = schoolId;
        RecipientAccountId = recipientAccountId;
        Title = title;
        Body = body;
        SourceKey = sourceKey;
    }

    private Notification(int schoolId, string recipientAccountId, SchoolEvent schoolEvent)
    {
        SchoolId = schoolId;
        RecipientAccountId = recipientAccountId;
        SchoolEvent = schoolEvent;
        Title = schoolEvent.Title;
        Body = schoolEvent.Description;
    }

    /// <summary>
    /// A notification the outbox delivered in the recipient's inbox (T-011.1). It is not tied to a school event; <paramref name="sourceKey"/>
    /// names the message it came from, so the same message reaches an account once.
    /// </summary>
    public static Notification FromMessage(int schoolId, string recipientAccountId, string title, string? body, string sourceKey)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientAccountId);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(recipientAccountId.Length, RecipientMaxLength, nameof(recipientAccountId));
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(title.Length, SchoolEvent.TitleMaxLength, nameof(title));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(body?.Length ?? 0, SchoolEvent.DescriptionMaxLength, nameof(body));
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceKey);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sourceKey.Length, SourceKeyMaxLength, nameof(sourceKey));

        return new Notification(schoolId, recipientAccountId, title.Trim(), string.IsNullOrWhiteSpace(body) ? null : body.Trim(), sourceKey);
    }

    public static Notification For(SchoolEvent schoolEvent, string recipientAccountId)
    {
        ArgumentNullException.ThrowIfNull(schoolEvent);
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientAccountId);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(recipientAccountId.Length, RecipientMaxLength, nameof(recipientAccountId));

        return new Notification(schoolEvent.SchoolId, recipientAccountId, schoolEvent);
    }

    /// <summary>Marks the notification as read. The first time it is read is kept.</summary>
    public void MarkRead(DateTimeOffset at)
    {
        ReadAt ??= at.ToUniversalTime();
    }

    public int SchoolId { get; private set; }

    public string RecipientAccountId { get; private set; } = string.Empty;

    /// <summary>The school event this notification is about, or <c>null</c> for a notification from the outbox.</summary>
    public int? SchoolEventId { get; private set; }

    public SchoolEvent? SchoolEvent { get; private set; }

    /// <summary>The outbox message this notification came from, or <c>null</c> for a school event's notification.</summary>
    public string? SourceKey { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Body { get; private set; }

    public DateTimeOffset? ReadAt { get; private set; }
}
