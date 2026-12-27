using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Attendance;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Queries.GetExamResults;

/// <summary>
/// One subject of a student's result: the course, the marks obtained of the maximum, and whether it passed. A paper with no score
/// yet is pending; an absent paper counts as zero; an exempt paper is left out of the totals.
/// </summary>
public sealed record ExamResultSubjectDto(string Subject, decimal Obtained, decimal Maximum, bool Passed, bool IsPending, bool IsAbsent, bool IsExempt, string? Remarks);

/// <summary>
/// A student's results in a published term: their subjects, the total and the weighted percentage. The total and maximum add up the
/// papers that count (not exempt ones). The percentage weights each paper by its assessment weight and is null while any counted paper is pending.
/// </summary>
public sealed record ExamResultRowDto(Guid StudentId, string StudentName, IReadOnlyList<ExamResultSubjectDto> Subjects, decimal Total, decimal Maximum, decimal? Percentage, decimal? AttendancePercentage);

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
            select new { paper.CourseId, course.ClassOfferingId, course.Name, assessment.Id, assessment.MaximumScore, assessment.Weight, paper.PassingMarks })
            .ToListAsync(cancellationToken);

        // The term has no dates of its own: its attendance window is the school's academic year with the term's name (EDP-9).
        var yearWindow = await _context.AcademicYears.AsNoTracking()
            .Where(y => y.Name == term.AcademicYear)
            .Select(y => new { y.StartDate, y.EndDate })
            .FirstOrDefaultAsync(cancellationToken);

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
                select new { enrolment.Id, enrolment.StudentUserDetailsId, person.PublicId, Name = person.FirstName + " " + person.LastName })
                .ToListAsync(cancellationToken);
            var enrolmentIds = students.Select(s => s.Id).ToList();
            var scores = await _context.Scores.AsNoTracking()
                .Where(s => assessmentIds.Contains(s.AssessmentId) && enrolmentIds.Contains(s.EnrolmentId))
                .Select(s => new { s.EnrolmentId, s.AssessmentId, s.Value, s.IsAbsent, s.IsExempt, s.Remarks })
                .ToListAsync(cancellationToken);

            var attendance = new List<AttendanceCount>();
            if (yearWindow is not null)
            {
                var studentUserIds = students.Select(s => s.StudentUserDetailsId).ToList();
                attendance = await (
                    from mark in _context.AttendanceMarks.AsNoTracking()
                    join register in _context.AttendanceRegisters.AsNoTracking() on mark.RegisterId equals register.Id
                    where register.Date >= yearWindow.StartDate && register.Date <= yearWindow.EndDate && studentUserIds.Contains(mark.StudentUserDetailsId)
                    group mark by new { mark.StudentUserDetailsId, mark.Status } into g
                    select new AttendanceCount(g.Key.StudentUserDetailsId, g.Key.Status, g.Count()))
                    .ToListAsync(cancellationToken);
            }

            foreach (var student in students)
            {
                var counts = attendance.Where(a => a.StudentUserDetailsId == student.StudentUserDetailsId).ToList();
                decimal? attendancePercentage = yearWindow is null ? null : AttendancePercentage.Of(
                    CountOf(counts, AttendanceStatus.Present),
                    CountOf(counts, AttendanceStatus.Absent),
                    CountOf(counts, AttendanceStatus.Late),
                    CountOf(counts, AttendanceStatus.Excused),
                    CountOf(counts, AttendanceStatus.HalfDay));

                var subjects = classPapers
                    .Select(p =>
                    {
                        var score = scores.FirstOrDefault(s => s.EnrolmentId == student.Id && s.AssessmentId == p.Id);
                        if (score is { IsExempt: true })
                        {
                            return new ExamResultSubjectDto(p.Name, 0m, p.MaximumScore, true, false, false, true, score.Remarks);
                        }

                        if (score is null)
                        {
                            return new ExamResultSubjectDto(p.Name, 0m, p.MaximumScore, false, true, false, false, null);
                        }

                        var obtained = score.Value;
                        return new ExamResultSubjectDto(p.Name, obtained, p.MaximumScore, obtained >= p.PassingMarks, false, score.IsAbsent, false, score.Remarks);
                    })
                    .ToList();
                var counted = classPapers.Zip(subjects).Where(pair => !pair.Second.IsExempt).ToList();
                var total = counted.Sum(c => c.Second.Obtained);
                var maximum = counted.Sum(c => c.Second.Maximum);
                decimal? percentage = counted.Any(c => c.Second.IsPending)
                    ? null
                    : WeightedPercentage(counted.Select(c => (c.Second.Obtained, c.Second.Maximum, c.First.Weight)));
                result.Add(new ExamResultRowDto(student.PublicId, student.Name, subjects, total, maximum, percentage, attendancePercentage));
            }
        }

        return result;
    }

    private static int CountOf(IEnumerable<AttendanceCount> counts, AttendanceStatus status) =>
        counts.Where(c => c.Status == status).Sum(c => c.Count);

    private sealed record AttendanceCount(int StudentUserDetailsId, AttendanceStatus Status, int Count);

    /// <summary>Each paper's ratio of marks, weighted by its assessment weight, as a percentage rounded to one decimal place.</summary>
    private static decimal WeightedPercentage(IEnumerable<(decimal Obtained, decimal Maximum, decimal Weight)> papers)
    {
        var list = papers.ToList();
        var totalWeight = list.Sum(p => p.Weight);
        if (totalWeight == 0m)
        {
            return 0m;
        }

        var weighted = list.Sum(p => p.Maximum == 0m ? 0m : p.Obtained / p.Maximum * p.Weight);
        return Math.Round(weighted * 100m / totalWeight, 1);
    }
}
