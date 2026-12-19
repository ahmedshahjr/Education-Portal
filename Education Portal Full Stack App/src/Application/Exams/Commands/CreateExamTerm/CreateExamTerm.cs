using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Commands.CreateExamTerm;

/// <summary>
/// Creates an exam term for one campus and academic year, graded with one of the school's grading scales (EDP-36). The academic
/// coordinator (an administrator or a user with the Create right) makes it. Needs the Exams module, on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Create)]
public record CreateExamTermCommand
{
    public Guid CampusId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string AcademicYear { get; init; } = string.Empty;

    public Guid GradingScaleId { get; init; }
}

public class CreateExamTermCommandValidator : AbstractValidator<CreateExamTermCommand>
{
    public CreateExamTermCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Name).NotEmpty().MaximumLength(Domain.Entities.ExamTerm.NameMaxLength);
        RuleFor(c => c.AcademicYear).NotEmpty().MaximumLength(Domain.Entities.ExamTerm.AcademicYearMaxLength);
        RuleFor(c => c.GradingScaleId).NotEmpty();
    }
}

public class CreateExamTermCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public CreateExamTermCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(CreateExamTermCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Exams, AccessRight.Create, cancellationToken);
        var gradingScaleId = await _context.GradingScales.ResolveIdAsync(request.GradingScaleId, cancellationToken);

        var term = Domain.Entities.ExamTerm.Create(_tenant.SchoolId, campusId, request.Name, request.AcademicYear, gradingScaleId);
        _context.ExamTerms.Add(term);
        await _context.SaveChangesAsync(cancellationToken);

        return term.PublicId;
    }
}
