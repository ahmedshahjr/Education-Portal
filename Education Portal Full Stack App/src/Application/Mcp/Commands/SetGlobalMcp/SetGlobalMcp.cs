using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Commands.SetGlobalMcp;

[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record SetGlobalMcpCommand(bool Enabled);

public class SetGlobalMcpCommandHandler(IApplicationDbContext context, ISecurityAuditLog audit)
{
    public async Task Handle(SetGlobalMcpCommand request, CancellationToken cancellationToken)
    {
        var setting = await context.McpPlatformSettings.FirstOrDefaultAsync(cancellationToken);
        if (setting is null)
        {
            setting = new McpPlatformSetting();
            context.McpPlatformSettings.Add(setting);
        }

        setting.SetEnabled(request.Enabled);
        await context.SaveChangesAsync(cancellationToken);
        await audit.WriteAsync(
            SecurityAuditEventType.McpSettingChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(McpPlatformSetting),
            targetId: setting.PublicId.ToString(),
            details: $$"""{"setting":"platform","enabled":{{(request.Enabled ? "true" : "false")}}}""");
    }
}
