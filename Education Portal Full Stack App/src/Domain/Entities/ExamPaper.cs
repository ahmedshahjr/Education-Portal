using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One subject paper of an exam term (the table <c>ExamPapers</c>, EDP-36): the course it is for, the assessment whose scores
/// hold the marks (so the gradebook is reused, not duplicated), the date and the passing marks. Its maximum comes from the assessment.
/// One paper per course per term.
/// </summary>
public class ExamPaper : BaseAuditableEntity, ITenantOwned
{
    private ExamPaper()
    {
        // For EF Core.
    }

    private ExamPaper(int schoolId, int campusId, int examTermId, int courseId, int assessmentId, DateOnly paperDate, decimal passingMarks)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        ExamTermId = examTermId;
        CourseId = courseId;
        AssessmentId = assessmentId;
        PaperDate = paperDate;
        PassingMarks = passingMarks;
    }

    /// <summary>Creates a paper. The passing marks must lie between 0 and the assessment's maximum score.</summary>
    public static ExamPaper Create(
        int schoolId, int campusId, int examTermId, int courseId, int assessmentId, DateOnly paperDate, decimal passingMarks, decimal maximumMarks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(examTermId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(courseId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(assessmentId);
        ArgumentOutOfRangeException.ThrowIfNegative(passingMarks);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(passingMarks, maximumMarks);

        return new ExamPaper(schoolId, campusId, examTermId, courseId, assessmentId, paperDate, passingMarks);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int ExamTermId { get; private set; }

    public int CourseId { get; private set; }

    public int AssessmentId { get; private set; }

    public DateOnly PaperDate { get; private set; }

    public decimal PassingMarks { get; private set; }
}
