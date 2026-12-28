using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>A student's score in one assessment (the table <c>Scores</c>): from 0 to the assessment's maximum, one per pair.</summary>
public class Score : BaseAuditableEntity, ITenantOwned
{
    public const int RemarksMaxLength = 500;

    private Score()
    {
        // For EF Core.
    }

    private Score(int schoolId, int assessmentId, int enrolmentId, decimal value)
    {
        SchoolId = schoolId;
        AssessmentId = assessmentId;
        EnrolmentId = enrolmentId;
        Value = value;
    }

    public static Score Record(int schoolId, int assessmentId, int enrolmentId, decimal value, decimal maximumScore)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(assessmentId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(enrolmentId);
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, maximumScore);

        return new Score(schoolId, assessmentId, enrolmentId, value);
    }

    /// <summary>Changes the score. The same bounds apply as when it is recorded. A changed mark is neither absent nor exempt.</summary>
    public void Change(decimal value, decimal maximumScore)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, maximumScore);

        Value = value;
        IsAbsent = false;
        IsExempt = false;
    }

    /// <summary>The student sat the paper and was absent: counts as zero in the totals.</summary>
    public void MarkAbsent()
    {
        Value = 0m;
        IsAbsent = true;
        IsExempt = false;
    }

    /// <summary>The student is exempt from the paper: it is left out of the totals and its weight is spread over the other papers.</summary>
    public void MarkExempt()
    {
        Value = 0m;
        IsAbsent = false;
        IsExempt = true;
    }

    public int SchoolId { get; private set; }

    public int AssessmentId { get; private set; }

    public int EnrolmentId { get; private set; }

    public decimal Value { get; private set; }

    public bool IsAbsent { get; private set; }

    public bool IsExempt { get; private set; }

    /// <summary>An optional note from the teacher, shown on the mark sheet and the report card.</summary>
    public string? Remarks { get; private set; }

    /// <summary>Sets the remarks. Blank clears them; longer than <see cref="RemarksMaxLength"/> is refused.</summary>
    public void SetRemarks(string? remarks)
    {
        var trimmed = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed?.Length ?? 0, RemarksMaxLength, nameof(remarks));
        Remarks = trimmed;
    }
}
