using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Enums;
using EducationPortal.Application.Exams.Common;

namespace EducationPortal.Application.Exams.Queries.GetMarkSheet;

/// <summary>
/// One mark sheet with its roster: every active student of the course's class with the marks entered so far, the class average
/// and the pass percentage for the principal's review (EDP-36). Needs the Exams module and the View right on its campus.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetMarkSheetQuery
{
    public Guid ExamPaperId { get; init; }
}

public class GetMarkSheetQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IMarkSheetReaders _markSheetReaders;

    public GetMarkSheetQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IMarkSheetReaders markSheetReaders)
    {
        _markSheetReaders = markSheetReaders;
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<MarkSheetDetailDto> Handle(GetMarkSheetQuery request, CancellationToken cancellationToken)
    {
        var paperId = await _context.ExamPapers.ResolveIdAsync(request.ExamPaperId, cancellationToken);
        var paper = await _context.ExamPapers.AsNoTracking().SingleAsync(p => p.Id == paperId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(paper.CampusId, ModuleCode.Exams, AccessRight.View, cancellationToken);

        var course = await _context.Courses.AsNoTracking().SingleAsync(c => c.Id == paper.CourseId, cancellationToken);
        await _markSheetReaders.EnsureMayReadAsync(course.TeacherUserDetailsId, paper.CampusId, cancellationToken);
        var assessment = await _context.Assessments.AsNoTracking().SingleAsync(a => a.Id == paper.AssessmentId, cancellationToken);
        var sheet = await _context.MarkSheets.AsNoTracking().SingleAsync(s => s.ExamPaperId == paperId, cancellationToken);
        var bands = await (
            from term in _context.ExamTerms.AsNoTracking()
            join band in _context.GradingBands.AsNoTracking() on term.GradingScaleId equals band.GradingScaleId
            where term.Id == paper.ExamTermId
            select new GradeBand(band.MinPercent, band.MaxPercent, band.Letter, band.Points))
            .ToListAsync(cancellationToken);

        // The roster is the class's active students; their marks are the scores of their enrolments in this assessment.
        var roster = await (
            from enrolment in _context.Enrolments.AsNoTracking()
            join profile in _context.StudentProfiles.AsNoTracking() on enrolment.StudentUserDetailsId equals profile.UserDetailsId
            join person in _context.UserDetails.AsNoTracking() on enrolment.StudentUserDetailsId equals person.Id
            where enrolment.ClassOfferingId == course.ClassOfferingId && profile.Status == StudentStatus.Active
            orderby person.FirstName, person.LastName, person.Id
            select new { EnrolmentId = enrolment.Id, person.PublicId, Name = person.FirstName + " " + person.LastName, enrolment.RollNumber, person.AdmissionNumber })
            .ToListAsync(cancellationToken);

        var enrolmentIds = roster.Select(r => r.EnrolmentId).ToList();
        var marks = await _context.Scores.AsNoTracking()
            .Where(s => s.AssessmentId == assessment.Id && enrolmentIds.Contains(s.EnrolmentId))
            .Select(s => new { s.EnrolmentId, s.Value, s.IsAbsent, s.IsExempt, s.Remarks })
            .ToListAsync(cancellationToken);
        var markByEnrolment = marks.ToDictionary(m => m.EnrolmentId);

        var rows = roster
            .Select(r =>
            {
                // An exempt student has no marks on this paper: the row is left out of the average and the pass percentage.
                var mark = markByEnrolment.GetValueOrDefault(r.EnrolmentId);
                var isExempt = mark is { IsExempt: true };
                decimal? obtained = isExempt || mark is null ? null : mark.Value;
                var grade = obtained is { } earned && assessment.MaximumScore > 0 && bands.Count > 0
                    ? GradeScale.BandFor(bands, GradeScale.Round(earned / assessment.MaximumScore * 100m)).Letter
                    : null;
                return new MarkSheetRowDto(
                    r.PublicId,
                    r.Name,
                    obtained,
                    obtained is { } o && o >= paper.PassingMarks,
                    r.RollNumber,
                    r.AdmissionNumber,
                    grade,
                    mark is { IsAbsent: true },
                    isExempt,
                    mark?.Remarks);
            })
            .ToList();

        var entered = rows.Where(r => r.ObtainedMarks is not null).Select(r => r.ObtainedMarks!.Value).ToList();
        var average = entered.Count == 0 ? (decimal?)null : Math.Round(entered.Average(), 1);
        var passPercentage = entered.Count == 0 ? (decimal?)null : Math.Round(rows.Count(r => r.Passed) * 100m / entered.Count, 1);

        var termPublished = await _context.ExamTerms.AnyAsync(t => t.Id == paper.ExamTermId && t.IsPublished, cancellationToken);

        return new MarkSheetDetailDto(
            paper.PublicId,
            assessment.PublicId,
            course.Name,
            paper.PaperDate,
            assessment.MaximumScore,
            paper.PassingMarks,
            sheet.Status,
            sheet.ReturnRemarks,
            sheet.IsEditable,
            termPublished,
            average,
            passPercentage,
            rows);
    }
}
