using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Queries.GetExamResults;

/// <summary>One subject of a student's result: the course, the marks obtained of the maximum, and whether it passed.</summary>
public sealed record ExamResultSubjectDto(string Subject, decimal Obtained, decimal Maximum, bool Passed);

/// <summary>A student's results in a published term: their subjects, the total and the percentage.</summary>
public sealed record ExamResultRowDto(Guid StudentId, string StudentName, IReadOnlyList<ExamResultSubjectDto> Subjects, decimal Total, decimal Maximum, decimal Percentage);

/// <summary>
/// The results of a published exam term (EDP-37): each student's approved marks, one per subject paper. Only approved sheets of a
/// published term are shown, so a draft or returned mark is never reported. Needs the Exams module and the View right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetExamResultsQuery
{
    public Guid ExamTermId { get; init; }
}

public class GetExamResultsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetExamResultsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<ExamResultRowDto>> Handle(GetExamResultsQuery request, CancellationToken cancellationToken)
    {
        var termId = await _context.ExamTerms.ResolveIdAsync(request.ExamTermId, cancellationToken);
        var term = await _context.ExamTerms.AsNoTracking().SingleAsync(t => t.Id == termId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(term.CampusId, ModuleCode.Exams, AccessRight.View, cancellationToken);

        if (!term.IsPublished)
        {
            throw CalendarRules.Invalid(nameof(request.ExamTermId), ValidationMessages.ExamTermNotPublished);
        }

        var papers = await (
            from paper in _context.ExamPapers.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on paper.CourseId equals course.Id
            join assessment in _context.Assessments.AsNoTracking() on paper.AssessmentId equals assessment.Id
            join sheet in _context.MarkSheets.AsNoTracking() on paper.Id equals sheet.ExamPaperId
            where paper.ExamTermId == termId && sheet.Status == MarkSheetStatus.Approved
            select new { paper.CourseId, course.ClassOfferingId, course.Name, assessment.Id, assessment.MaximumScore, paper.PassingMarks })
            .ToListAsync(cancellationToken);

        var result = new List<ExamResultRowDto>();
        foreach (var classGroup in papers.GroupBy(p => p.ClassOfferingId))
        {
            var classPapers = classGroup.ToList();
            var assessmentIds = classPapers.Select(p => p.Id).ToList();
            var students = await (
                from enrolment in _context.Enrolments.AsNoTracking()
                join profile in _context.StudentProfiles.AsNoTracking() on enrolment.StudentUserDetailsId equals profile.UserDetailsId
                join person in _context.UserDetails.AsNoTracking() on enrolment.StudentUserDetailsId equals person.Id
                where enrolment.ClassOfferingId == classGroup.Key && profile.Status == StudentStatus.Active
                orderby person.FirstName, person.LastName, person.Id
                select new { enrolment.Id, person.PublicId, Name = person.FirstName + " " + person.LastName })
                .ToListAsync(cancellationToken);
            var enrolmentIds = students.Select(s => s.Id).ToList();
            var scores = await _context.Scores.AsNoTracking()
                .Where(s => assessmentIds.Contains(s.AssessmentId) && enrolmentIds.Contains(s.EnrolmentId))
                .Select(s => new { s.EnrolmentId, s.AssessmentId, s.Value })
                .ToListAsync(cancellationToken);

            foreach (var student in students)
            {
                var subjects = classPapers
                    .Select(p =>
                    {
                        var score = scores.FirstOrDefault(s => s.EnrolmentId == student.Id && s.AssessmentId == p.Id);
                        var obtained = score?.Value ?? 0m;
                        return new ExamResultSubjectDto(p.Name, obtained, p.MaximumScore, obtained >= p.PassingMarks);
                    })
                    .ToList();
                var total = subjects.Sum(s => s.Obtained);
                var maximum = subjects.Sum(s => s.Maximum);
                var percentage = maximum == 0 ? 0m : Math.Round(total * 100m / maximum, 1);
                result.Add(new ExamResultRowDto(student.PublicId, student.Name, subjects, total, maximum, percentage));
            }
        }

        return result;
    }
}
