using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using System.Globalization;

namespace EducationPortal.Application.Clubs.Commands.UpdateClub;

/// <summary>
/// Changes a club: name, category, advisor, capacity, schedule and whether it is active. Its campus does not change, and
/// the capacity cannot go below the current roster. Needs the Academic setup module. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Edit)]
public record UpdateClubCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The club's public id, taken from the route.</summary>
    public Guid ClubId { get; init; }

    public string Name { get; init; } = string.Empty;

    public ClubCategory Category { get; init; }

    public Guid AdvisorId { get; init; }

    public int Capacity { get; init; }

    public string? Schedule { get; init; }

    public bool IsActive { get; init; } = true;
}

public class UpdateClubCommandValidator : AbstractValidator<UpdateClubCommand>
{
    public UpdateClubCommandValidator()
    {
        RuleFor(c => c.ClubId).NotEmpty();
        RuleFor(c => c.AdvisorId).NotEmpty();
        RuleFor(c => c.Category).IsInEnum();
        ClubRules.ClubFields(this, c => c.Name, c => c.Capacity, c => c.Schedule);
    }
}

public class UpdateClubCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;

    public UpdateClubCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
    }

    public async Task Handle(UpdateClubCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var club = await _context.Clubs.FirstOrDefaultAsync(c => c.SchoolId == schoolId && c.PublicId == request.ClubId, cancellationToken);
        Guard.Against.NotFound(request.ClubId, club);

        await _campusAccess.EnsureCampusAsync(club.CampusId, ModuleCode.AcademicSetup, AccessRight.Edit, cancellationToken);

        var advisorId = await ClubRules.ResolveAdvisorAsync(_context, request.AdvisorId, cancellationToken);
        await ClubRules.EnsureNameFreeAsync(_context, club.CampusId, club.Id, request.Name, cancellationToken);

        var members = await _context.ClubMemberships.CountAsync(m => m.ClubId == club.Id, cancellationToken);
        if (request.Capacity < members)
        {
            throw ClubRules.Invalid("Capacity", ValidationMessages.ClubCapacityBelowMembers);
        }

        club.Change(request.Name, request.Category, advisorId, request.Capacity, request.Schedule, request.IsActive);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.ClubChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(Club),
            targetId: club.Id.ToString(CultureInfo.InvariantCulture));
    }
}
