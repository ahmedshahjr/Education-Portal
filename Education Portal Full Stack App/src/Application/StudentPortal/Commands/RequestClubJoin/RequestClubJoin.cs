using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EducationPortal.Application.StudentPortal.Commands.RequestClubJoin;

/// <summary>The signed-in student asks to join a club (EDP-17). Needs the Clubs module and the View right.</summary>
[Authorize(Module = ModuleCode.Clubs, Right = AccessRight.View)]
public record RequestClubJoinCommand
{
    /// <summary>The club's public id, taken from the route.</summary>
    public Guid ClubId { get; init; }
}

public class RequestClubJoinCommandValidator : AbstractValidator<RequestClubJoinCommand>
{
    public RequestClubJoinCommandValidator()
    {
        RuleFor(c => c.ClubId).NotEmpty();
    }
}

/// <summary>
/// Records a join request from the signed-in student. The student must be assigned to the club's campus, the club must be active and
/// accept members, and the student must not already be a member or have a pending request. A coordinator decides it later.
/// </summary>
public class RequestClubJoinCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public RequestClubJoinCommandHandler(
        IApplicationDbContext context,
        ISecurityAuditLog auditLog,
        IIdentityService identityService,
        IUser user,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _identityService = identityService;
        _user = user;
        _tenant = tenant;
        _time = time;
    }

    public async Task Handle(RequestClubJoinCommand request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, null, cancellationToken);

        var club = await _context.Clubs.FirstOrDefaultAsync(c => c.SchoolId == schoolId && c.PublicId == request.ClubId, cancellationToken);
        Guard.Against.NotFound(request.ClubId, club);
        await _campusAccess.EnsureCampusAsync(club.CampusId, ModuleCode.Clubs, AccessRight.View, cancellationToken);
        await ClubRules.EnsureStudentOnCampusAsync(_context, personId, club.CampusId, cancellationToken);
        if (!club.AcceptsMembers)
        {
            throw ClubRules.Invalid("ClubId", ValidationMessages.ClubInactive);
        }

        if (await _context.ClubMemberships.AnyAsync(m => m.ClubId == club.Id && m.StudentUserDetailsId == personId, cancellationToken))
        {
            throw ClubRules.Invalid("ClubId", ValidationMessages.StudentAlreadyInClub);
        }

        if (await _context.ClubJoinRequests.AnyAsync(r => r.ClubId == club.Id && r.StudentUserDetailsId == personId && r.DecidedAt == null, cancellationToken))
        {
            throw ClubRules.Invalid("ClubId", ValidationMessages.ClubJoinAlreadyPending);
        }

        _context.ClubJoinRequests.Add(ClubJoinRequest.Create(schoolId, club.Id, personId, _time.GetUtcNow()));
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.ClubChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(ClubJoinRequest),
            targetId: club.Id.ToString(CultureInfo.InvariantCulture));
    }
}
