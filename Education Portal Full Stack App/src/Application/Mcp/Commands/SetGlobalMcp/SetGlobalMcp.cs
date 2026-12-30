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
        // Every row is set, so a second row left by two first saves at once cannot keep the platform on.
        var settings = await context.McpPlatformSettings.OrderBy(s => s.Id).ToListAsync(cancellationToken);
        if (settings.Count == 0)
        {
            settings.Add(new McpPlatformSetting());
            context.McpPlatformSettings.Add(settings[0]);
        }

        foreach (var row in settings)
        {
            row.SetEnabled(request.Enabled);
        }

        var setting = settings[0];
        await context.SaveChangesAsync(cancellationToken);
        await audit.WriteAsync(
            SecurityAuditEventType.McpSettingChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(McpPlatformSetting),
            targetId: setting.PublicId.ToString(),
            details: $$"""{"setting":"platform","enabled":{{(request.Enabled ? "true" : "false")}}}""");
    }
}
