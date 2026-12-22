using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using System.Globalization;

namespace EducationPortal.Application.Clubs.Commands.AddClubMember;

/// <summary>
/// Puts a student on a club's roster. The club must be active and have a free seat, the student must be on the club's campus
/// and not on the roster already. Needs the Academic setup module. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Edit)]
public record AddClubMemberCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The club's public id, taken from the route.</summary>
    public Guid ClubId { get; init; }

    /// <summary>The student's person id (the id the student directory returns).</summary>
    public Guid StudentId { get; init; }
}

public class AddClubMemberCommandValidator : AbstractValidator<AddClubMemberCommand>
{
    public AddClubMemberCommandValidator()
    {
        RuleFor(c => c.ClubId).NotEmpty();
        RuleFor(c => c.StudentId).NotEmpty();
    }
}

public class AddClubMemberCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;

    public AddClubMemberCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
    }

    public async Task Handle(AddClubMemberCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var club = await _context.Clubs.FirstOrDefaultAsync(c => c.SchoolId == schoolId && c.PublicId == request.ClubId, cancellationToken);
        Guard.Against.NotFound(request.ClubId, club);
        await _campusAccess.EnsureCampusAsync(club.CampusId, ModuleCode.AcademicSetup, AccessRight.Edit, cancellationToken);

        if (!club.IsActive)
        {
            throw ClubRules.Invalid("ClubId", ValidationMessages.ClubInactive);
        }

        // The student is named by the person's public id, the id the student directory returns.
        var student = await _context.StudentProfiles.FirstOrDefaultAsync(s => s.SchoolId == schoolId && s.UserDetails.PublicId == request.StudentId, cancellationToken);
        Guard.Against.NotFound(request.StudentId, student);
        await ClubRules.EnsureStudentOnCampusAsync(_context, student.UserDetailsId, club.CampusId, cancellationToken);

        if (await _context.ClubMemberships.AnyAsync(m => m.ClubId == club.Id && m.StudentProfileId == student.Id, cancellationToken))
        {
            throw ClubRules.Invalid("StudentId", ValidationMessages.StudentAlreadyInClub);
        }

        var members = await _context.ClubMemberships.CountAsync(m => m.ClubId == club.Id, cancellationToken);
        if (members >= club.Capacity)
        {
            throw ClubRules.Invalid("ClubId", ValidationMessages.ClubFull);
        }

        _context.ClubMemberships.Add(ClubMembership.Create(schoolId, club.CampusId, club.Id, student.Id));
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.ClubChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(ClubMembership),
            targetId: club.Id.ToString(CultureInfo.InvariantCulture));
    }
}
