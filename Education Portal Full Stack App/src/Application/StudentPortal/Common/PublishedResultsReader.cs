using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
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
                Subject = course.Name,
                EnrolmentId = enrolment.Id,
                AssessmentId = assessment.Id,
                assessment.MaximumScore,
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
        var scores = await context.Scores.AsNoTracking()
            .Where(s => enrolmentIds.Contains(s.EnrolmentId) && assessmentIds.Contains(s.AssessmentId))
            .Select(s => new { s.EnrolmentId, s.AssessmentId, s.Value })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => new { r.TermId, r.Name, r.AcademicYear, r.PublishedAt })
            .OrderBy(g => g.Key.Name)
            .Select(g =>
            {
                var subjects = g.Select(r =>
                    {
                        var obtained = scores.FirstOrDefault(s => s.EnrolmentId == r.EnrolmentId && s.AssessmentId == r.AssessmentId)?.Value ?? 0m;
                        return new MyResultSubjectDto(r.Subject, obtained, r.MaximumScore, obtained >= r.PassingMarks);
                    })
                    .OrderBy(s => s.Subject)
                    .ToList();
                var total = subjects.Sum(s => s.Obtained);
                var maximum = subjects.Sum(s => s.Maximum);
                var percentage = maximum == 0 ? 0m : Math.Round(total * 100m / maximum, 1);
                return new MyTermResultDto(g.Key.TermId, g.Key.Name, g.Key.AcademicYear, subjects, total, maximum, percentage, g.Key.PublishedAt);
            })
            .ToList();
    }
}
