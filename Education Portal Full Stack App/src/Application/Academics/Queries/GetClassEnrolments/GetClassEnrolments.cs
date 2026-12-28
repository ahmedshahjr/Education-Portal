using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Academics.Queries.GetClassEnrolments;

/// <summary>The students enrolled in one class offering, with the status and final result of each enrolment (EDP-38 promotion screen).</summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.View)]
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetClassEnrolmentsQuery
{
    public Guid ClassOfferingId { get; init; }
}

public record ClassEnrolmentDto
{
    /// <summary>The enrolment's public id, used to set its roll number.</summary>
    public Guid EnrolmentId { get; init; }

    public Guid StudentId { get; init; }

    /// <summary>The student's roll number in this class, or <c>null</c> when none is given.</summary>
    public string? RollNumber { get; init; }

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public EnrolmentStatus Status { get; init; }

    /// <summary>The student's result over the approved exam papers of the class (EDP-38).</summary>
    public FinalExamResult FinalResult { get; init; } = FinalExamResult.Pending;
}

public class GetClassEnrolmentsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetClassEnrolmentsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<ClassEnrolmentDto>> Handle(GetClassEnrolmentsQuery request, CancellationToken cancellationToken)
    {
        var classOfferingId = await _context.ClassOfferings.ResolveIdAsync(request.ClassOfferingId, cancellationToken);
        var campusId = await _context.ClassOfferings.Where(o => o.Id == classOfferingId).Select(o => o.CampusId).SingleAsync(cancellationToken);

        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Exams, AccessRight.View, cancellationToken);

        var enrolments = await (
            from e in _context.Enrolments
            join u in _context.UserDetails on e.StudentUserDetailsId equals u.Id
            where e.ClassOfferingId == classOfferingId
            orderby u.FirstName, u.LastName
            select new
            {
                e.Id,
                Dto = new ClassEnrolmentDto
                {
                    EnrolmentId = e.PublicId,
                    RollNumber = e.RollNumber,
                    StudentId = u.PublicId,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Status = e.Status,
                },
            }).ToListAsync(cancellationToken);

        var results = await FinalResultsAsync(classOfferingId, enrolments.Select(e => e.Id).ToList(), cancellationToken);
        return enrolments.Select(e => e.Dto with { FinalResult = results[e.Id] }).ToList();
    }

    /// <summary>
    /// The result of each enrolment over the approved papers of the class. Fail when an approved paper is below its passing marks;
    /// Pending when no paper is approved yet or a paper has no score for the student; otherwise Pass. A paper the student is exempt
    /// from is left out, as in the published results, so a student exempt from every paper stays Pending.
    /// </summary>
    private async Task<Dictionary<int, FinalExamResult>> FinalResultsAsync(int classOfferingId, IReadOnlyList<int> enrolmentIds, CancellationToken cancellationToken)
    {
        var papers = await (
            from sheet in _context.MarkSheets
            join paper in _context.ExamPapers on sheet.ExamPaperId equals paper.Id
            join course in _context.Courses on paper.CourseId equals course.Id
            where sheet.Status == MarkSheetStatus.Approved && course.ClassOfferingId == classOfferingId
            select new ApprovedPaper(paper.AssessmentId, paper.PassingMarks))
            .ToListAsync(cancellationToken);

        var assessmentIds = papers.Select(p => p.AssessmentId).Distinct().ToList();
        var scores = await _context.Scores
            .Where(s => enrolmentIds.Contains(s.EnrolmentId) && assessmentIds.Contains(s.AssessmentId))
            .Select(s => new { s.EnrolmentId, s.AssessmentId, s.Value, s.IsExempt })
            .ToListAsync(cancellationToken);
        var scoreByKey = scores.ToDictionary(s => (s.EnrolmentId, s.AssessmentId), s => new PaperScore(s.Value, s.IsExempt));

        return enrolmentIds.ToDictionary(id => id, id => ResultFor(id, papers, scoreByKey));
    }

    private static FinalExamResult ResultFor(int enrolmentId, IReadOnlyList<ApprovedPaper> papers, IReadOnlyDictionary<(int EnrolmentId, int AssessmentId), PaperScore> scoreByKey)
    {
        if (papers.Count == 0)
        {
            return FinalExamResult.Pending;
        }

        var missing = false;
        var marked = 0;
        foreach (var paper in papers)
        {
            if (!scoreByKey.TryGetValue((enrolmentId, paper.AssessmentId), out var score))
            {
                missing = true;
                continue;
            }

            if (score.IsExempt)
            {
                continue;
            }

            marked++;
            if (score.Value < paper.PassingMarks)
            {
                return FinalExamResult.Fail;
            }
        }

        return missing || marked == 0 ? FinalExamResult.Pending : FinalExamResult.Pass;
    }

    private sealed record PaperScore(decimal Value, bool IsExempt);

    private sealed record ApprovedPaper(int AssessmentId, decimal PassingMarks);
}
