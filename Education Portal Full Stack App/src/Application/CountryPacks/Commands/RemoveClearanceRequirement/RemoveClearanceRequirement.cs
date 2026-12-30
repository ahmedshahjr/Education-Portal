using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.CountryPacks.Commands.RemoveClearanceRequirement;

/// <summary>Removes a clearance a country pack requires (EDP-53). Master tenant administrators only; audited (SEC-LOG-03).</summary>
[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record RemoveClearanceRequirementCommand
{
    public string Code { get; init; } = string.Empty;

    public Guid Id { get; init; }
}

public class RemoveClearanceRequirementCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog)
{
    public async Task Handle(RemoveClearanceRequirementCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code.ToUpperInvariant();
        var requirement = await context.CountryClearanceRequirements
            .SingleOrDefaultAsync(r => r.PublicId == request.Id && r.PackCode == code, cancellationToken)
            ?? throw new NotFoundException(nameof(CountryClearanceRequirement), request.Id.ToString());

        context.CountryClearanceRequirements.Remove(requirement);
        await context.SaveChangesAsync(cancellationToken);

        await auditLog.WriteAsync(
            SecurityAuditEventType.ClearanceRequirementChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(CountryClearanceRequirement),
            targetId: requirement.Id.ToString(CultureInfo.InvariantCulture));
    }
}
