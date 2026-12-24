using Ardalis.GuardClauses;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.RequestHostelOutPass;

/// <summary>
/// Asks for an out-pass for a boarder, to be collected by a guardian (EDP-72). The boarder must hold an open bed at the campus, and the
/// guardian must be allowed to collect them: a guardian without that right is refused, not recorded. Needs the Hostel module and the
/// Create right on the campus. The pass is not yet authorized; that needs the guardian's consent.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Create)]
public record RequestHostelOutPassCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid CampusId { get; init; }

    /// <summary>The boarder's person public id.</summary>
    public Guid StudentId { get; init; }

    /// <summary>The guardian's person public id.</summary>
    public Guid GuardianId { get; init; }

    public string Reason { get; init; } = string.Empty;

    public DateTimeOffset OutAt { get; init; }

    public DateTimeOffset ExpectedReturnAt { get; init; }
}

public class RequestHostelOutPassCommandValidator : AbstractValidator<RequestHostelOutPassCommand>
{
    public RequestHostelOutPassCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.GuardianId).NotEmpty();
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(HostelOutPass.ReasonMaxLength);
        RuleFor(c => c.ExpectedReturnAt).GreaterThan(c => c.OutAt);
    }
}

public class RequestHostelOutPassCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ISecurityAuditLog _auditLog;

    public RequestHostelOutPassCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, ISecurityAuditLog auditLog)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
    }

    public async Task<Guid> Handle(RequestHostelOutPassCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Hostel, AccessRight.Create, cancellationToken);

        var profile = await _context.StudentProfiles
            .FirstOrDefaultAsync(s => s.SchoolId == schoolId && s.UserDetails.PublicId == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(request.StudentId.ToString(), nameof(StudentProfile));

        // Only a boarder of this campus can leave on a pass: an open bed here is the proof.
        var boardingCampus = await _context.HostelBedAllocations.AsNoTracking()
            .Where(a => a.SchoolId == schoolId && a.StudentUserDetailsId == profile.UserDetailsId && a.EndedOn == null)
            .Select(a => (int?)a.CampusId)
            .FirstOrDefaultAsync(cancellationToken);
        if (boardingCampus != campusId)
        {
            throw HostelRules.Invalid("StudentId", ValidationMessages.HostelStudentNotBoarding);
        }

        var guardianId = await HostelOutPassGuards.ResolvePersonIdAsync(_context, schoolId, request.GuardianId, cancellationToken);
        await HostelOutPassGuards.EnsureGuardianMayCollectAsync(
            _context, _auditLog, schoolId, profile.UserDetailsId, guardianId, nameof(UserDetails), request.StudentId, cancellationToken);

        var pass = HostelOutPass.Request(schoolId, campusId, profile.UserDetailsId, guardianId, request.Reason, request.OutAt, request.ExpectedReturnAt);
        _context.HostelOutPasses.Add(pass);
        await _context.SaveChangesAsync(cancellationToken);
        return pass.PublicId;
    }
}
