using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Commands.SetSchoolMcpBlock;

[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record SetSchoolMcpBlockCommand(Guid SchoolId, bool Blocked);

public class SetSchoolMcpBlockCommandHandler(IApplicationDbContext context, ISecurityAuditLog audit)
{
    public async Task Handle(SetSchoolMcpBlockCommand request, CancellationToken cancellationToken)
    {
        var school = await context.Schools
            .Where(s => s.PublicId == request.SchoolId && !s.IsMaster)
            .Select(s => new { s.Id })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(request.SchoolId.ToString(), nameof(School));

        var setting = await context.GetOrAddAsync(school.Id, cancellationToken);
        setting.SetBlockedByPlatform(request.Blocked);
        await context.SaveChangesAsync(cancellationToken);
        await audit.WriteAsync(
            SecurityAuditEventType.McpSettingChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(McpSchoolSetting),
            targetId: setting.PublicId.ToString(),
            details: $$"""{"setting":"block","blocked":{{(request.Blocked ? "true" : "false")}}}""");
    }
}
