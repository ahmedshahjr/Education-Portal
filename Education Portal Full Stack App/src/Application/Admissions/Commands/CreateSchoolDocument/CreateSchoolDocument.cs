using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Commands.CreateSchoolDocument;

/// <summary>
/// Adds a document to the school's checklist for admissions (EDP-29). A critical document must be in before a child is
/// enrolled; a missing non-critical one makes the child provisional. Needs the Admissions module and the Create right.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Create)]
public record CreateSchoolDocumentCommand
{
    public string Name { get; init; } = string.Empty;

    public bool IsCritical { get; init; }
}

public class CreateSchoolDocumentCommandValidator : AbstractValidator<CreateSchoolDocumentCommand>
{
    public CreateSchoolDocumentCommandValidator()
    {
        RuleFor(c => c.Name)
            .NotEmpty()
            .MaximumLength(SchoolDocument.NameMaxLength);
    }
}

public class CreateSchoolDocumentCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public CreateSchoolDocumentCommandHandler(IApplicationDbContext context, ICurrentTenant tenant)
    {
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(CreateSchoolDocumentCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var taken = await _context.SchoolDocuments.AnyAsync(d => d.Name == name, cancellationToken);
        if (taken)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Name), ValidationMessages.SchoolDocumentNameTaken)]);
        }

        var document = SchoolDocument.Create(_tenant.SchoolId, name, request.IsCritical);
        _context.SchoolDocuments.Add(document);
        await _context.SaveChangesAsync(cancellationToken);
        return document.PublicId;
    }
}
