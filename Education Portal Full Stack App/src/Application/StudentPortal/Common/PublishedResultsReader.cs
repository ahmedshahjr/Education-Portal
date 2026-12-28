using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Common;

/// <summary>
/// One student's approved marks in published exam terms, per term (EDP-64, EDP-65). A draft, submitted or returned mark is never
/// read. The caller decides which campuses count: <c>null</c> means every campus.
/// </summary>
internal static class PublishedResultsReader
{
    public static async Task<IReadOnlyList<MyTermResultDto>> ReadAsync(
        IApplicationDbContext context,
        int studentPersonId,
        IReadOnlyCollection<int>? allowedCampusIds,
        string? subject,
        Guid? examTermId,
        CancellationToken cancellationToken)
    {
        var rows = await (
            from enrolment in context.Enrolments.AsNoTracking()
            join course in context.Courses.AsNoTracking() on enrolment.ClassOfferingId equals course.ClassOfferingId
            join paper in context.ExamPapers.AsNoTracking() on course.Id equals paper.CourseId
            join term in context.ExamTerms.AsNoTracking() on paper.ExamTermId equals term.Id
            join campus in context.Campuses.AsNoTracking() on term.CampusId equals campus.Id
            join offering in context.ClassOfferings.AsNoTracking() on enrolment.ClassOfferingId equals offering.Id
            join assessment in context.Assessments.AsNoTracking() on paper.AssessmentId equals assessment.Id
            join sheet in context.MarkSheets.AsNoTracking() on paper.Id equals sheet.ExamPaperId
            where enrolment.StudentUserDetailsId == studentPersonId
                && term.IsPublished
                && sheet.Status == MarkSheetStatus.Approved
            select new
            {
                TermId = term.PublicId,
                term.CampusId,
                term.Name,
                term.AcademicYear,
                term.GradingScaleId,
                CampusName = campus.Name,
                ClassOfferingId = offering.Id,
                offering.Level,
                enrolment.RollNumber,
                Subject = course.Name,
                EnrolmentId = enrolment.Id,
                AssessmentId = assessment.Id,
                assessment.MaximumScore,
                assessment.Weight,
                paper.PassingMarks,
                term.PublishedAt,
            })
            .ToListAsync(cancellationToken);

        rows = allowedCampusIds is null
            ? rows
            : rows.Where(r => allowedCampusIds.Contains(r.CampusId)).ToList();

        if (subject is not null)
        {
            rows = rows.Where(r => r.Subject == subject).ToList();
        }

        if (examTermId is not null)
        {
            rows = rows.Where(r => r.TermId == examTermId).ToList();
        }

        if (rows.Count == 0)
        {
            return [];
        }

        var enrolmentIds = rows.Select(r => r.EnrolmentId).Distinct().ToList();
        var assessmentIds = rows.Select(r => r.AssessmentId).Distinct().ToList();
        var scores = (await context.Scores.AsNoTracking()
            .Where(s => enrolmentIds.Contains(s.EnrolmentId) && assessmentIds.Contains(s.AssessmentId))
            .Select(s => new { s.EnrolmentId, s.AssessmentId, Score = new ExamScoreValue(s.Value, s.IsAbsent, s.IsExempt, s.Remarks) })
            .ToListAsync(cancellationToken))
            .ToDictionary(s => (s.EnrolmentId, s.AssessmentId), s => s.Score);

        var scaleIds = rows.Select(r => r.GradingScaleId).Distinct().ToList();
        var bands = (await context.GradingBands.AsNoTracking()
            .Where(b => scaleIds.Contains(b.GradingScaleId))
            .Select(b => new { b.GradingScaleId, Band = new GradeBand(b.MinPercent, b.MaxPercent, b.Letter, b.Points) })
            .ToListAsync(cancellationToken))
            .ToLookup(b => b.GradingScaleId, b => b.Band);

        var classIds = rows.Select(r => r.ClassOfferingId).Distinct().ToList();
        var sections = await ExamStudentReader.SectionNamesAsync(context, classIds, [studentPersonId], cancellationToken);
        var attendance = new Dictionary<string, decimal?>();
        foreach (var year in rows.Select(r => r.AcademicYear).Distinct())
        {
            attendance[year] = (await ExamStudentReader.AttendanceAsync(context, year, [studentPersonId], cancellationToken)).GetValueOrDefault(studentPersonId);
        }

        return rows
            .GroupBy(r => r.TermId)
            .OrderBy(g => g.First().Name)
            .Select(g =>
            {
                var term = g.First();
                var outcome = ExamOutcome.Of(
                    g.OrderBy(r => r.Subject)
                        .Select(r => new ExamPaperScore(r.Subject, r.MaximumScore, r.PassingMarks, r.Weight, scores.GetValueOrDefault((r.EnrolmentId, r.AssessmentId))))
                        .ToList(),
                    bands[term.GradingScaleId].ToList());
                return new MyTermResultDto(
                    term.TermId,
                    term.Name,
                    term.AcademicYear,
                    term.CampusName,
                    term.Level,
                    sections.GetValueOrDefault((term.ClassOfferingId, studentPersonId)),
                    term.RollNumber,
                    outcome.Subjects,
                    outcome.Total,
                    outcome.Maximum,
                    outcome.Percentage,
                    outcome.Passed,
                    outcome.Grade,
                    outcome.GradePoints,
                    attendance[term.AcademicYear],
                    term.PublishedAt);
            })
            .ToList();
    }
}
