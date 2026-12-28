using EducationPortal.Domain.Academics;

namespace EducationPortal.Application.Exams.Common;

/// <summary>
/// One subject of a student's result: the course, the marks obtained of the maximum, and whether it passed. A paper with no score
/// yet is pending; an absent paper counts as zero; an exempt paper is left out of the totals. The grade is the letter the term's
/// scale gives the marks, null for a pending or exempt paper.
/// </summary>
public sealed record ExamResultSubjectDto(
    string Subject, decimal Obtained, decimal Maximum, bool Passed, bool IsPending, bool IsAbsent, bool IsExempt, string? Remarks, string? Grade = null);

/// <summary>One paper that counts for a student, with the student's score (null while none is recorded).</summary>
public sealed record ExamPaperScore(string Subject, decimal Maximum, decimal PassingMarks, decimal Weight, ExamScoreValue? Score);

/// <summary>A recorded score: the marks, the absent and exempt flags and the teacher's remarks.</summary>
public sealed record ExamScoreValue(decimal Value, bool IsAbsent, bool IsExempt, string? Remarks);

/// <summary>
/// What a student's papers of one term add up to (EDP-37). Every place that shows a result (staff screens, the student and parent
/// portals, the PDFs and the CSV) uses this one calculation, so they never disagree. The total and maximum add up the papers that
/// count (not exempt ones). The percentage weights each paper by its assessment weight. The percentage, the pass result, the grade
/// and the grade points are null while a counted paper is pending, and when every paper is exempt.
/// </summary>
public sealed record ExamOutcome(
    IReadOnlyList<ExamResultSubjectDto> Subjects, decimal Total, decimal Maximum, decimal? Percentage, bool? Passed, string? Grade, decimal? GradePoints)
{
    public static ExamOutcome Of(IReadOnlyList<ExamPaperScore> papers, IReadOnlyList<GradeBand> bands)
    {
        var subjects = papers.Select(p => SubjectOf(p, bands)).ToList();
        var counted = papers.Where(p => p.Score is not { IsExempt: true }).ToList();
        var total = counted.Sum(ObtainedOf);
        var maximum = counted.Sum(p => p.Maximum);
        if (counted.Count == 0 || counted.Any(p => p.Score is null))
        {
            return new ExamOutcome(subjects, total, maximum, null, null, null, null);
        }

        var percent = PercentOf(counted, total, maximum);
        return new ExamOutcome(
            subjects,
            total,
            maximum,
            Math.Round(percent, 1, MidpointRounding.AwayFromZero),
            counted.All(p => ObtainedOf(p) >= p.PassingMarks),
            BandOf(percent, bands)?.Letter,
            GradePointsOf(counted, bands));
    }

    private static ExamResultSubjectDto SubjectOf(ExamPaperScore paper, IReadOnlyList<GradeBand> bands) =>
        paper.Score switch
        {
            null => new ExamResultSubjectDto(paper.Subject, 0m, paper.Maximum, false, true, false, false, null),
            { IsExempt: true } exempt => new ExamResultSubjectDto(paper.Subject, 0m, paper.Maximum, true, false, false, true, exempt.Remarks),
            var score => new ExamResultSubjectDto(
                paper.Subject, score.Value, paper.Maximum, score.Value >= paper.PassingMarks, false, score.IsAbsent, false, score.Remarks,
                BandOf(PaperPercent(paper), bands)?.Letter),
        };

    /// <summary>The weighted percent, or the plain one when no paper has a weight.</summary>
    private static decimal PercentOf(IReadOnlyCollection<ExamPaperScore> counted, decimal total, decimal maximum)
    {
        var totalWeight = counted.Sum(p => p.Weight);
        if (totalWeight > 0m)
        {
            return counted.Sum(p => PaperPercent(p) * p.Weight) / totalWeight;
        }

        return maximum == 0m ? 0m : total * 100m / maximum;
    }

    /// <summary>The GPA of the papers whose band has grade points, by the same rule as the course report card.</summary>
    private static decimal? GradePointsOf(IEnumerable<ExamPaperScore> counted, IReadOnlyList<GradeBand> bands) =>
        GradeScale.Gpa(counted
            .Select(p => (BandOf(PaperPercent(p), bands)?.Points, p.Weight))
            .Where(p => p.Points is not null)
            .Select(p => (p.Points!.Value, p.Weight))
            .ToList());

    private static GradeBand? BandOf(decimal percent, IReadOnlyList<GradeBand> bands) =>
        bands.Count == 0 ? null : GradeScale.BandFor(bands, percent);

    private static decimal PaperPercent(ExamPaperScore paper) => paper.Maximum == 0m ? 0m : ObtainedOf(paper) * 100m / paper.Maximum;

    private static decimal ObtainedOf(ExamPaperScore paper) => paper.Score?.Value ?? 0m;
}
