using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EducationPortal.Application.Clubs.Commands.SetClubStatus;

/// <summary>
/// Makes a club active or inactive. A club with history is never deleted (EDP-62): an inactive club takes no new members and keeps
/// its roster and achievements. Needs the Academic setup module with the Edit right. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Edit)]
[Authorize(Module = ModuleCode.Clubs)]
public record SetClubStatusCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The club's public id, taken from the route.</summary>
    public Guid ClubId { get; init; }

    public bool IsActive { get; init; }
}

public class SetClubStatusCommandValidator : AbstractValidator<SetClubStatusCommand>
{
    public SetClubStatusCommandValidator()
    {
        RuleFor(c => c.ClubId).NotEmpty();
    }
}

public class SetClubStatusCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;

    public SetClubStatusCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
    }

    public async Task Handle(SetClubStatusCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var club = await _context.Clubs.FirstOrDefaultAsync(c => c.SchoolId == schoolId && c.PublicId == request.ClubId, cancellationToken);
        Guard.Against.NotFound(request.ClubId, club);
        await _campusAccess.EnsureCampusAsync(club.CampusId, ModuleCode.AcademicSetup, AccessRight.Edit, cancellationToken);

        if (request.IsActive)
        {
            club.Activate();
        }
        else
        {
            club.Deactivate();
        }

        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.ClubChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(Club),
            targetId: club.Id.ToString(CultureInfo.InvariantCulture));
    }
}
