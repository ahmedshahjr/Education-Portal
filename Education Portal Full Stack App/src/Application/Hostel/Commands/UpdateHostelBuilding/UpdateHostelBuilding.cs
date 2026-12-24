using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.UpdateHostelBuilding;

/// <summary>Renames a hostel building or changes its gender policy. The Edit right is checked on the building's campus. Needs the Hostel module.</summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Edit)]
public record UpdateHostelBuildingCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid BuildingId { get; init; }

    public string Name { get; init; } = string.Empty;

    /// <summary>Stored only. Nothing matches it against students until the minor-data privacy review is done.</summary>
    public SchoolGenderPolicy GenderPolicy { get; init; }

    /// <summary>What each boarder pays per month for meals. Null means meals are not billed.</summary>
    public decimal? MonthlyMessRate { get; init; }
}

public class UpdateHostelBuildingCommandValidator : AbstractValidator<UpdateHostelBuildingCommand>
{
    public UpdateHostelBuildingCommandValidator()
    {
        RuleFor(b => b.BuildingId).NotEmpty();
        RuleFor(b => b.GenderPolicy).IsInEnum().OverridePropertyName("GenderPolicy");
        HostelRules.BuildingFields(this, b => b.Name, b => b.MonthlyMessRate);
    }
}

public class UpdateHostelBuildingCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public UpdateHostelBuildingCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(UpdateHostelBuildingCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var building = await _context.HostelBuildings.FirstOrDefaultAsync(b => b.SchoolId == schoolId && b.PublicId == request.BuildingId, cancellationToken);
        Guard.Against.NotFound(request.BuildingId, building);
        await _campusAccess.EnsureCampusAsync(building.CampusId, ModuleCode.Hostel, AccessRight.Edit, cancellationToken);

        var trimmed = request.Name.Trim();
        if (trimmed != building.Name)
        {
            await HostelRules.EnsureBuildingNameFreeAsync(_context, building.CampusId, trimmed, cancellationToken);
        }

        building.Update(request.Name, request.GenderPolicy, request.MonthlyMessRate);
        await _context.SaveChangesAsync(cancellationToken);
        return building.PublicId;
    }
}
