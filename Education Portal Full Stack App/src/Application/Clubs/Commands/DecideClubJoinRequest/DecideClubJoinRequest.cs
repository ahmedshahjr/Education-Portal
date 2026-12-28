using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EducationPortal.Application.Clubs.Commands.DecideClubJoinRequest;

/// <summary>
/// Approves or rejects a student's join request (EDP-17). Needs the Academic setup module and the Edit right on the club's campus.
/// Approval adds the student to the roster in the same transaction, and refuses a full or inactive club. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Edit)]
[Authorize(Module = ModuleCode.Clubs)]
public record DecideClubJoinRequestCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The join request's public id, taken from the route.</summary>
    public Guid RequestId { get; init; }

    /// <summary>True to approve the request, false to reject it.</summary>
    public bool Approve { get; init; }
}

public class DecideClubJoinRequestCommandValidator : AbstractValidator<DecideClubJoinRequestCommand>
{
    public DecideClubJoinRequestCommandValidator()
    {
        RuleFor(c => c.RequestId).NotEmpty();
    }
}

public class DecideClubJoinRequestCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public DecideClubJoinRequestCommandHandler(
        IApplicationDbContext context,
        ISecurityAuditLog auditLog,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
        _time = time;
    }

    public async Task Handle(DecideClubJoinRequestCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var join = await _context.ClubJoinRequests.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RequestId, cancellationToken);
        Guard.Against.NotFound(request.RequestId, join);
        var club = await _context.Clubs.FirstAsync(c => c.Id == join.ClubId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(club.CampusId, ModuleCode.AcademicSetup, AccessRight.Edit, cancellationToken);
        if (!join.IsPending)
        {
            throw ClubRules.Invalid("RequestId", ValidationMessages.ClubJoinNotPending);
        }

        var now = _time.GetUtcNow();
        if (!request.Approve)
        {
            join.Reject(now);
            await _context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            await ApproveAsync(schoolId, club, join, now, cancellationToken);
        }

        await _auditLog.WriteAsync(
            SecurityAuditEventType.ClubChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(ClubJoinRequest),
            targetId: join.Id.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>The roster check, the membership and the decision are saved in one transaction, so a full club never gets a member (EDP-62).</summary>
    private async Task ApproveAsync(int schoolId, Club club, ClubJoinRequest join, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!club.AcceptsMembers)
        {
            throw ClubRules.Invalid("RequestId", ValidationMessages.ClubInactive);
        }

        if (await _context.ClubMemberships.AnyAsync(m => m.ClubId == club.Id && m.StudentUserDetailsId == join.StudentUserDetailsId, cancellationToken))
        {
            throw ClubRules.Invalid("RequestId", ValidationMessages.StudentAlreadyInClub);
        }

        await _context.ExecuteInTransactionAsync(async token =>
        {
            var currentMembers = await _context.ClubMemberships.CountAsync(m => m.ClubId == club.Id, token);
            if (!club.HasRoomFor(currentMembers))
            {
                throw ClubRules.Invalid("RequestId", ValidationMessages.ClubFull);
            }

            _context.ClubMemberships.Add(ClubMembership.Create(schoolId, club.Id, join.StudentUserDetailsId));
            club.RecordRosterChange();
            join.Approve(now);
            try
            {
                await _context.SaveChangesAsync(token);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw ClubRules.Invalid("RequestId", ValidationMessages.ClubFull);
            }

            return true;
        }, cancellationToken);
    }
}
