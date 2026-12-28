using EducationPortal.Application.Academics.Common;

using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Exams.Commands.CreateExamPaper;

/// <summary>
/// Adds a subject paper to an exam term (EDP-36). The paper is an assessment of the course, so its marks are the course's scores
/// (the gradebook is reused): it takes the maximum marks and the weight in the course percent. Its empty mark sheet is created
/// as a draft. One paper per course per term; the course must be on the term's campus. Needs the Exams module and the Create right.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Create)]
public record CreateExamPaperCommand
{
    public Guid ExamTermId { get; init; }

    public Guid CourseId { get; init; }

    public DateOnly PaperDate { get; init; }

    public decimal MaximumMarks { get; init; }

    public decimal PassingMarks { get; init; }

    public decimal Weight { get; init; }
}

public class CreateExamPaperCommandValidator : AbstractValidator<CreateExamPaperCommand>
{
    public CreateExamPaperCommandValidator()
    {
        RuleFor(c => c.ExamTermId).NotEmpty();
        RuleFor(c => c.CourseId).NotEmpty();
        RuleFor(c => c.MaximumMarks).GreaterThan(0m);
        RuleFor(c => c.PassingMarks).GreaterThanOrEqualTo(0m);
        RuleFor(c => c.Weight).InclusiveBetween(0m, 100m);
    }
}

public class CreateExamPaperCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public CreateExamPaperCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<Guid> Handle(CreateExamPaperCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var termId = await _context.ExamTerms.ResolveIdAsync(request.ExamTermId, cancellationToken);
        var term = await _context.ExamTerms.AsNoTracking().SingleAsync(t => t.Id == termId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(term.CampusId, ModuleCode.Exams, AccessRight.Create, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, term.CampusId, DataLockSection.ExamsMarkSheets, DataLockRules.Today(_clock), cancellationToken);
        if (term.IsPublished)
        {
            throw CalendarRules.Invalid(nameof(request.ExamTermId), ValidationMessages.ExamTermPublishedNoPapers);
        }

        var courseId = await _context.Courses.ResolveIdAsync(request.CourseId, cancellationToken);
        var course = await _context.Courses.AsNoTracking().SingleAsync(c => c.Id == courseId, cancellationToken);
        if (course.CampusId != term.CampusId)
        {
            throw CalendarRules.Invalid(nameof(request.CourseId), ValidationMessages.ExamCourseOtherCampus);
        }

        if (await _context.ExamPapers.AnyAsync(p => p.ExamTermId == termId && p.CourseId == courseId, cancellationToken))
        {
            throw CalendarRules.Invalid(nameof(request.CourseId), ValidationMessages.ExamPaperExists);
        }

        var weightSoFar = await _context.Assessments.Where(a => a.CourseId == courseId).SumAsync(a => a.Weight, cancellationToken);
        if (weightSoFar + request.Weight > 100m)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Weight), ValidationMessages.AssessmentWeightsTooHigh)]);
        }

        if (request.PassingMarks > request.MaximumMarks)
        {
            throw CalendarRules.Invalid(nameof(request.PassingMarks), ValidationMessages.ExamPassingMarksOutOfRange);
        }

        // The paper's marks are an assessment of the course. Its name shows the term, and it is cut to the assessment's length.
        var name = $"{term.Name} - {course.Name}";
        var assessment = Assessment.Create(schoolId, courseId, name.Length > Assessment.NameMaxLength ? name[..Assessment.NameMaxLength] : name, request.Weight, request.MaximumMarks);
        _context.Assessments.Add(assessment);
        await _context.SaveChangesAsync(cancellationToken);

        var paper = ExamPaper.Create(schoolId, term.CampusId, termId, courseId, assessment.Id, request.PaperDate, request.PassingMarks, request.MaximumMarks);
        _context.ExamPapers.Add(paper);
        await _context.SaveChangesAsync(cancellationToken);

        _context.MarkSheets.Add(MarkSheet.Create(schoolId, term.CampusId, paper.Id));
        await _context.SaveChangesAsync(cancellationToken);

        return paper.PublicId;
    }
}
