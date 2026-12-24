using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Hostel.Commands.CreateHostelBuilding;

/// <summary>Adds a hostel building to a campus of the school. Names are unique per campus. Needs the Hostel module and the Create right.</summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Create)]
public record CreateHostelBuildingCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid CampusId { get; init; }

    public string Name { get; init; } = string.Empty;

    /// <summary>Stored only. Nothing matches it against students until the minor-data privacy review is done.</summary>
    public SchoolGenderPolicy GenderPolicy { get; init; }

    /// <summary>What each boarder pays per month for meals. Null means meals are not billed.</summary>
    public decimal? MonthlyMessRate { get; init; }
}

public class CreateHostelBuildingCommandValidator : AbstractValidator<CreateHostelBuildingCommand>
{
    public CreateHostelBuildingCommandValidator()
    {
        RuleFor(b => b.CampusId).NotEmpty();
        RuleFor(b => b.GenderPolicy).IsInEnum().OverridePropertyName("GenderPolicy");
        HostelRules.BuildingFields(this, b => b.Name, b => b.MonthlyMessRate);
    }
}

public class CreateHostelBuildingCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public CreateHostelBuildingCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(CreateHostelBuildingCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Hostel, AccessRight.Create, cancellationToken);

        await HostelRules.EnsureBuildingNameFreeAsync(_context, campusId, request.Name, cancellationToken);

        var building = HostelBuilding.Create(schoolId, campusId, request.Name, request.GenderPolicy, request.MonthlyMessRate);
        _context.HostelBuildings.Add(building);
        await _context.SaveChangesAsync(cancellationToken);

        return building.PublicId;
    }
}
