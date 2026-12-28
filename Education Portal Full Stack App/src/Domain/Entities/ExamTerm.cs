using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// An examination term of one campus and academic year, graded with one of the school's grading scales (the table <c>ExamTerms</c>,
/// EDP-36). Its subject papers are <see cref="ExamPaper"/> rows. Owned by the school and covered by the tenant filter (SEC-AUTHZ-03).
/// </summary>
public class ExamTerm : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 100;
    public const int AcademicYearMaxLength = 20;
    public const int AccountIdMaxLength = 450;

    private ExamTerm()
    {
        // For EF Core.
    }

    private ExamTerm(int schoolId, int campusId, string name, string academicYear, int gradingScaleId)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        Name = name;
        AcademicYear = academicYear;
        GradingScaleId = gradingScaleId;
    }

    public static ExamTerm Create(int schoolId, int campusId, string name, string academicYear, int gradingScaleId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gradingScaleId);

        var trimmedName = (name ?? string.Empty).Trim();
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmedName, nameof(name));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedName.Length, NameMaxLength, nameof(name));

        var trimmedYear = (academicYear ?? string.Empty).Trim();
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmedYear, nameof(academicYear));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedYear.Length, AcademicYearMaxLength, nameof(academicYear));

        return new ExamTerm(schoolId, campusId, trimmedName, trimmedYear, gradingScaleId);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string AcademicYear { get; private set; } = string.Empty;

    public int GradingScaleId { get; private set; }

    /// <summary>True once the principal publishes the term: its approved marks become the results and its marks are locked (EDP-37).</summary>
    public bool IsPublished { get; private set; }

    public DateTimeOffset? PublishedAt { get; private set; }

    public string? PublishedByAccountId { get; private set; }

    /// <summary>Publishes the term. Only the caller checks that every paper is approved; publishing is not repeated.</summary>
    public void Publish(string publisherAccountId, DateTimeOffset at)
    {
        if (IsPublished)
        {
            throw new InvalidOperationException("The exam term is already published.");
        }

        var trimmed = (publisherAccountId ?? string.Empty).Trim();
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed, nameof(publisherAccountId));
        IsPublished = true;
        PublishedAt = at;
        PublishedByAccountId = trimmed;
    }

    /// <summary>Takes the results back so that a mark can be corrected (EDP-37). The term can be published again afterwards.</summary>
    public void Unpublish()
    {
        if (!IsPublished)
        {
            throw new InvalidOperationException("The exam term is not published.");
        }

        IsPublished = false;
        PublishedAt = null;
        PublishedByAccountId = null;
    }
}
