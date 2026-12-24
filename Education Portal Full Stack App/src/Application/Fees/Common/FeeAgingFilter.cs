namespace EducationPortal.Application.Fees.Common;

/// <summary>The optional filters of the aging report: a section name and one bucket code. Null or empty means no filter.</summary>
public sealed record FeeAgingFilter(string? Section, string? Bucket)
{
    /// <summary>The section name trimmed, or null when none is given.</summary>
    public string? SectionName => string.IsNullOrWhiteSpace(Section) ? null : Section.Trim();

    /// <summary>The bucket code, or null when none is given.</summary>
    public string? BucketCode => string.IsNullOrWhiteSpace(Bucket) ? null : Bucket.Trim();
}
