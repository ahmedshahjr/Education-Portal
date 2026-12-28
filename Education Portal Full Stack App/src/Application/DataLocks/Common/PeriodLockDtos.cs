using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.DataLocks.Common;

/// <summary>
/// One section of a campus with its current cutoff, any active temporary unlock and the latest change to it (who and when, EDP-6).
/// </summary>
public record PeriodLockDto(
    DataLockSection Section,
    DateOnly? CutoffDate,
    bool IsUnlocked,
    DateTimeOffset? UnlockedUntil,
    string? UnlockReason,
    string? LastUpdatedBy,
    DateTimeOffset? LastUpdatedAt);

/// <summary>One entry of the lock history (cutoff change, temporary unlock or relock).</summary>
public record PeriodLockChangeDto(
    DataLockSection Section,
    PeriodLockChangeKind Kind,
    DateOnly? PreviousCutoff,
    DateOnly? NewCutoff,
    string? Reason,
    DateTimeOffset? ExpiresAt,
    string? ActorId,
    DateTimeOffset At);
