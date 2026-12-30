using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Commands.SetGlobalMcp;

/// <summary>The master tenant's switch for AI tool access in every school (ADR-029).</summary>
[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record SetGlobalMcpCommand(bool Enabled);

public class SetGlobalMcpCommandHandler(IApplicationDbContext context, ISecurityAuditLog audit)
{
    public async Task Handle(SetGlobalMcpCommand request, CancellationToken cancellationToken)
    {
        var master = await context.Schools.SingleAsync(s => s.IsMaster, cancellationToken);

        master.SetMcpEnabled(request.Enabled);
        await context.SaveChangesAsync(cancellationToken);
        await audit.WriteAsync(
            SecurityAuditEventType.McpSettingChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(School),
            targetId: master.PublicId.ToString(),
            details: $$"""{"setting":"global","enabled":{{(request.Enabled ? "true" : "false")}}}""");
    }
}
