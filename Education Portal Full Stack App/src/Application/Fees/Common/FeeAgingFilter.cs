using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// The optional filters of the aging report: a section name, one bucket code, and a due-date window (UTC days, both ends
/// inclusive). Null or empty means no filter.
/// </summary>
public sealed record FeeAgingFilter(string? Section, string? Bucket, DateTimeOffset? DueFrom, DateTimeOffset? DueTo, PaymentMethod? Method = null)
{
    /// <summary>The section name trimmed, or null when none is given.</summary>
    public string? SectionName => string.IsNullOrWhiteSpace(Section) ? null : Section.Trim();

    /// <summary>The bucket code, or null when none is given.</summary>
    public string? BucketCode => string.IsNullOrWhiteSpace(Bucket) ? null : Bucket.Trim();

    /// <summary>The first due day, or null.</summary>
    public DateOnly? FirstDueDay => DueFrom is { } from ? DateOnly.FromDateTime(from.UtcDateTime) : null;

    /// <summary>The last due day, or null.</summary>
    public DateOnly? LastDueDay => DueTo is { } to ? DateOnly.FromDateTime(to.UtcDateTime) : null;
}
