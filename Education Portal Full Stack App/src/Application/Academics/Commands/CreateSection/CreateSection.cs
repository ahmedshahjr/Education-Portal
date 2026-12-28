using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Academics.Commands.CreateSection;

/// <summary>Adds a section to a class offering on the offering's campus. Needs the Academic setup module and the Create right.</summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Create)]
public record CreateSectionCommand
{
    public Guid ClassOfferingId { get; init; }

    public string Name { get; init; } = string.Empty;
}

public class CreateSectionCommandValidator : AbstractValidator<CreateSectionCommand>
{
    public CreateSectionCommandValidator()
    {
        RuleFor(c => c.ClassOfferingId).NotEmpty();
        RuleFor(c => c.Name).NotEmpty().MaximumLength(Domain.Entities.Section.NameMaxLength);
    }
}

public class CreateSectionCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public CreateSectionCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(CreateSectionCommand request, CancellationToken cancellationToken)
    {
        var classOfferingId = await _context.ClassOfferings.ResolveIdAsync(request.ClassOfferingId, cancellationToken);

        // A section is on the campus of its class offering, so the request carries no campus of its own.
        var campusId = await _context.ClassOfferings.Where(o => o.Id == classOfferingId).Select(o => o.CampusId).SingleAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.AcademicSetup, AccessRight.Create, cancellationToken);

        var section = Domain.Entities.Section.Create(_tenant.SchoolId, campusId, classOfferingId, request.Name);
        _context.Sections.Add(section);
        await _context.SaveChangesAsync(cancellationToken);

        return section.PublicId;
    }
}
