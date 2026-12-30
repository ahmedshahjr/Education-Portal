using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Commands.SetSchoolMcp;

[Authorize(Roles = Roles.Administrator)]
public record SetSchoolMcpCommand(bool Enabled);

public class SetSchoolMcpCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ISecurityAuditLog audit)
{
    public async Task Handle(SetSchoolMcpCommand request, CancellationToken cancellationToken)
    {
        // The master tenant has the platform switch instead.
        if (tenant.IsMaster)
        {
            throw new ForbiddenAccessException();
        }

        var setting = await context.GetOrAddAsync(tenant.SchoolId, cancellationToken);
        setting.SetEnabled(request.Enabled);
        await context.SaveChangesAsync(cancellationToken);
        await audit.WriteAsync(
            SecurityAuditEventType.McpSettingChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(McpSchoolSetting),
            targetId: setting.PublicId.ToString(),
            details: $$"""{"setting":"school","enabled":{{(request.Enabled ? "true" : "false")}}}""");
    }
}
