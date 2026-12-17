using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Licensing.Commands.SetOfflineDeployment;

/// <summary>
/// Switches a school to offline or hybrid deployment, so its campus needs a licence lease (EDP-21). Only the master tenant
/// does it, for a school it names. Switching it off lifts the restriction. Audited.
/// </summary>
[Authorize(MasterTenant = true)]
public record SetOfflineDeploymentCommand
{
    /// <summary>The school's public id. The master tenant must send it.</summary>
    public Guid? SchoolId { get; init; }

    public bool Enabled { get; init; }
}

public class SetOfflineDeploymentCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ISecurityAuditLog _auditLog;

    public SetOfflineDeploymentCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ISecurityAuditLog auditLog)
    {
        _context = context;
        _tenant = tenant;
        _auditLog = auditLog;
    }

    public async Task Handle(SetOfflineDeploymentCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var state = await _context.LicenseStates.SingleOrDefaultAsync(s => s.SchoolId == schoolId, cancellationToken);
        if (state is null)
        {
            state = LicenseState.Create(schoolId);
            _context.LicenseStates.Add(state);
        }
        else if (state.OfflineDeployment == request.Enabled)
        {
            return;
        }

        state.SetOfflineDeployment(request.Enabled);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.OfflineDeploymentChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(LicenseState),
            targetId: schoolId.ToString(CultureInfo.InvariantCulture));
    }
}
