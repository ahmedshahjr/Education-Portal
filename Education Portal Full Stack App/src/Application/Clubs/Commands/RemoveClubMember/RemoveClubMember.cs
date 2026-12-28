using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using System.Globalization;

namespace EducationPortal.Application.Clubs.Commands.RemoveClubMember;

/// <summary>Takes a student off a club's roster. The student's achievements stay. Needs the Academic setup module. Audited (SEC-LOG-03).</summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Edit)]
[Authorize(Module = ModuleCode.Clubs)]
public record RemoveClubMemberCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid ClubId { get; init; }

    public Guid StudentId { get; init; }
}

public class RemoveClubMemberCommandValidator : AbstractValidator<RemoveClubMemberCommand>
{
    public RemoveClubMemberCommandValidator()
    {
        RuleFor(c => c.ClubId).NotEmpty();
        RuleFor(c => c.StudentId).NotEmpty();
    }
}

public class RemoveClubMemberCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;

    public RemoveClubMemberCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
    }

    public async Task Handle(RemoveClubMemberCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var club = await _context.Clubs.FirstOrDefaultAsync(c => c.SchoolId == schoolId && c.PublicId == request.ClubId, cancellationToken);
        Guard.Against.NotFound(request.ClubId, club);
        await _campusAccess.EnsureCampusAsync(club.CampusId, ModuleCode.AcademicSetup, AccessRight.Edit, cancellationToken);

        var membership = await _context.ClubMemberships
            .Where(m => m.ClubId == club.Id)
            .Join(_context.UserDetails, m => m.StudentUserDetailsId, u => u.Id, (m, u) => new { Membership = m, u.PublicId })
            .FirstOrDefaultAsync(x => x.PublicId == request.StudentId, cancellationToken);
        Guard.Against.NotFound(request.StudentId, membership);

        _context.ClubMemberships.Remove(membership.Membership);
        club.RecordRosterChange();
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.ClubChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(ClubMembership),
            targetId: club.Id.ToString(CultureInfo.InvariantCulture));
    }
}
