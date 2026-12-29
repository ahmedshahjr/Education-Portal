using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.AssignHostelWarden;

/// <summary>
/// Names a member of staff as warden of a hostel building. The person must hold a verified police clearance that has not
/// expired (the background check of EDP-53), otherwise the assignment is refused with <c>CLEARANCE_REQUIRED</c>. Needs the
/// Hostel module and the Edit right on the building's campus.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Edit)]
public record AssignHostelWardenCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid BuildingId { get; init; }

    /// <summary>The staff member's person public id.</summary>
    public Guid StaffId { get; init; }
}

public class AssignHostelWardenCommandValidator : AbstractValidator<AssignHostelWardenCommand>
{
    public AssignHostelWardenCommandValidator()
    {
        RuleFor(c => c.BuildingId).NotEmpty();
        RuleFor(c => c.StaffId).NotEmpty();
    }
}

public class AssignHostelWardenCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _timeProvider;

    public AssignHostelWardenCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(AssignHostelWardenCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var building = await _context.HostelBuildings.FirstOrDefaultAsync(b => b.SchoolId == schoolId && b.PublicId == request.BuildingId, cancellationToken);
        Guard.Against.NotFound(request.BuildingId, building);
        await _campusAccess.EnsureCampusAsync(building.CampusId, ModuleCode.Hostel, AccessRight.Edit, cancellationToken);

        var person = await _context.UserDetails.FirstOrDefaultAsync(u => u.SchoolId == schoolId && u.PublicId == request.StaffId, cancellationToken);
        Guard.Against.NotFound(request.StaffId, person);

        var alreadyWarden = await _context.HostelBuildingWardens.AnyAsync(w => w.BuildingId == building.Id && w.UserDetailsId == person.Id, cancellationToken);
        if (alreadyWarden)
        {
            throw HostelRules.Invalid("StaffId", ValidationMessages.HostelWardenAlreadyAssigned);
        }

        // Only a verified, unexpired police clearance passes. The guard throws CLEARANCE_REQUIRED otherwise.
        await StaffClearanceRules.EnsureClearedAsync(_context, _timeProvider, person.Id, ClearanceType.PoliceClearance, cancellationToken);
        await StaffClearanceRules.EnsureRequiredForSchoolAsync(_context, _timeProvider, schoolId, person.Id, cancellationToken);

        var warden = HostelBuildingWarden.Assign(schoolId, building.CampusId, building.Id, person.Id);
        _context.HostelBuildingWardens.Add(warden);
        await _context.SaveChangesAsync(cancellationToken);
        return warden.PublicId;
    }
}
