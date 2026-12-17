using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.DataLocks.Common;

/// <summary>One section of a campus with its current cutoff and any active temporary unlock.</summary>
public record PeriodLockDto(DataLockSection Section, DateOnly? CutoffDate, bool IsUnlocked, DateTimeOffset? UnlockedUntil, string? UnlockReason);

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
