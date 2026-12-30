using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Commands.SetSchoolMcp;

/// <summary>Switches AI tool access on or off for the host's school (ADR-029). Needs Users &amp; Roles with the Edit right.</summary>
[Authorize(Module = ModuleCode.UsersRoles, Right = AccessRight.Edit)]
public record SetSchoolMcpCommand(bool Enabled);

public class SetSchoolMcpCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ISecurityAuditLog audit)
{
    public async Task Handle(SetSchoolMcpCommand request, CancellationToken cancellationToken)
    {
        // The master tenant has the global switch instead.
        if (tenant.IsMaster)
        {
            throw new ForbiddenAccessException();
        }

        var schoolId = tenant.SchoolId;
        var school = await context.Schools.SingleAsync(s => s.Id == schoolId, cancellationToken);

        school.SetMcpEnabled(request.Enabled);
        await context.SaveChangesAsync(cancellationToken);
        await audit.WriteAsync(
            SecurityAuditEventType.McpSettingChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(School),
            targetId: school.PublicId.ToString(),
            details: $$"""{"setting":"school","enabled":{{(request.Enabled ? "true" : "false")}}}""");
    }
}
