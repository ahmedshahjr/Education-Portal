using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Queries.GetExamResults;

/// <summary>
/// A student's results in a published term: who they are (class, section, roll and admission numbers), their subjects and what
/// <see cref="ExamOutcome"/> makes of them, and the attendance percent over the term's academic year.
/// </summary>
public sealed record ExamResultRowDto(
    Guid StudentId,
    string StudentName,
    string? RollNumber,
    string? AdmissionNumber,
    ClassLevel ClassLevel,
    string? SectionName,
    IReadOnlyList<ExamResultSubjectDto> Subjects,
    decimal Total,
    decimal Maximum,
    decimal? Percentage,
    bool? Passed,
    string? Grade,
    decimal? GradePoints,
    decimal? AttendancePercentage);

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
            orderby course.Name
            select new { paper.CourseId, course.ClassOfferingId, course.Name, assessment.Id, assessment.MaximumScore, assessment.Weight, paper.PassingMarks })
            .ToListAsync(cancellationToken);

        var bands = await _context.GradingBands.AsNoTracking()
            .Where(b => b.GradingScaleId == term.GradingScaleId)
            .Select(b => new GradeBand(b.MinPercent, b.MaxPercent, b.Letter, b.Points))
            .ToListAsync(cancellationToken);

        var classIds = papers.Select(p => p.ClassOfferingId).Distinct().ToList();
        var assessmentIds = papers.Select(p => p.Id).ToList();
        var students = await (
            from enrolment in _context.Enrolments.AsNoTracking()
            join offering in _context.ClassOfferings.AsNoTracking() on enrolment.ClassOfferingId equals offering.Id
            join profile in _context.StudentProfiles.AsNoTracking() on enrolment.StudentUserDetailsId equals profile.UserDetailsId
            join person in _context.UserDetails.AsNoTracking() on enrolment.StudentUserDetailsId equals person.Id
            where classIds.Contains(enrolment.ClassOfferingId) && profile.Status == StudentStatus.Active
            orderby offering.Level, offering.Id, person.FirstName, person.LastName, person.Id
            select new
            {
                enrolment.Id,
                enrolment.ClassOfferingId,
                enrolment.StudentUserDetailsId,
                enrolment.RollNumber,
                offering.Level,
                person.PublicId,
                person.AdmissionNumber,
                Name = person.FirstName + " " + person.LastName,
            })
            .ToListAsync(cancellationToken);
        var enrolmentIds = students.Select(s => s.Id).ToList();
        var studentIds = students.Select(s => s.StudentUserDetailsId).Distinct().ToList();
        var scores = (await _context.Scores.AsNoTracking()
            .Where(s => assessmentIds.Contains(s.AssessmentId) && enrolmentIds.Contains(s.EnrolmentId))
            .Select(s => new { s.EnrolmentId, s.AssessmentId, Score = new ExamScoreValue(s.Value, s.IsAbsent, s.IsExempt, s.Remarks) })
            .ToListAsync(cancellationToken))
            .ToDictionary(s => (s.EnrolmentId, s.AssessmentId), s => s.Score);
        var sections = await ExamStudentReader.SectionNamesAsync(_context, classIds, studentIds, cancellationToken);
        var attendance = await ExamStudentReader.AttendanceAsync(_context, term.AcademicYear, studentIds, cancellationToken);

        return students
            .Select(student =>
            {
                var outcome = ExamOutcome.Of(
                    papers
                        .Where(p => p.ClassOfferingId == student.ClassOfferingId)
                        .Select(p => new ExamPaperScore(p.Name, p.MaximumScore, p.PassingMarks, p.Weight, scores.GetValueOrDefault((student.Id, p.Id))))
                        .ToList(),
                    bands);
                return new ExamResultRowDto(
                    student.PublicId,
                    student.Name,
                    student.RollNumber,
                    student.AdmissionNumber,
                    student.Level,
                    sections.GetValueOrDefault((student.ClassOfferingId, student.StudentUserDetailsId)),
                    outcome.Subjects,
                    outcome.Total,
                    outcome.Maximum,
                    outcome.Percentage,
                    outcome.Passed,
                    outcome.Grade,
                    outcome.GradePoints,
                    attendance.GetValueOrDefault(student.StudentUserDetailsId));
            })
            .ToList();
    }
}
