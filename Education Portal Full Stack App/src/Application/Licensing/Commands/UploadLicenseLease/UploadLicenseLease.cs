using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Licensing.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Licensing.Commands.UploadLicenseLease;

/// <summary>
/// Uploads a renewed signed licence lease for this school (EDP-21). Only the school's administrator may upload. It is
/// allowed while the school is restricted, because that is how it recovers. Accepted and refused uploads are audited.
/// </summary>
[Authorize(Roles = Roles.Administrator, Module = ModuleCode.School)]
[AllowWhileRestricted]
public record UploadLicenseLeaseCommand
{
    /// <summary>The compact ES256 licence (JWS) as issued by the control plane.</summary>
    public string Lease { get; init; } = string.Empty;
}

public class UploadLicenseLeaseCommandValidator : AbstractValidator<UploadLicenseLeaseCommand>
{
    public UploadLicenseLeaseCommandValidator()
    {
        RuleFor(c => c.Lease).NotEmpty().MaximumLength(LicenseLeaseVerifier.MaxCompactLength);
    }
}

public class UploadLicenseLeaseCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly LicenseLeaseVerifier _verifier;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _clock;

    public UploadLicenseLeaseCommandHandler(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        IUser user,
        LicenseLeaseVerifier verifier,
        ISecurityAuditLog auditLog,
        TimeProvider clock)
    {
        _context = context;
        _tenant = tenant;
        _user = user;
        _verifier = verifier;
        _auditLog = auditLog;
        _clock = clock;
    }

    public async Task Handle(UploadLicenseLeaseCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var schoolPublicId = await _context.Schools
            .Where(s => s.Id == schoolId)
            .Select(s => s.PublicId)
            .SingleAsync(cancellationToken);

        var now = _clock.GetUtcNow();
        var state = await _context.LicenseStates.SingleOrDefaultAsync(s => s.SchoolId == schoolId, cancellationToken);
        var current = await LicenseReader.CurrentLeaseAsync(_context, schoolId, cancellationToken);

        VerifiedLicenseLease verified;
        try
        {
            verified = _verifier.Verify(request.Lease, schoolPublicId, current, state?.LastObservedUtc, now);
        }
        catch (LicenseLeaseRejectedException rejected)
        {
            await _auditLog.WriteAsync(
                SecurityAuditEventType.LicenseLeaseRejected,
                SecurityAuditOutcome.Failure,
                actorUserId: _user.Id,
                targetType: nameof(LicenseLease),
                targetId: rejected.Reason.ToString());
            throw;
        }

        _context.LicenseLeases.Add(LicenseLease.Create(
            schoolId,
            verified.SequenceNumber,
            verified.KeyId,
            verified.TenantPublicId,
            verified.CountryPackCode,
            verified.Modules,
            verified.IssuedUtc,
            verified.ExpiresUtc));

        if (state is null)
        {
            state = LicenseState.Create(schoolId);
            _context.LicenseStates.Add(state);
        }

        state.Observe(now);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.LicenseLeaseUploaded,
            SecurityAuditOutcome.Success,
            actorUserId: _user.Id,
            targetType: nameof(LicenseLease),
            targetId: verified.SequenceNumber.ToString(CultureInfo.InvariantCulture));
    }
}
