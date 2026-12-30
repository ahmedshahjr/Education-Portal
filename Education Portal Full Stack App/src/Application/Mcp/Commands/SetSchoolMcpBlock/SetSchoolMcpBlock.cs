using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Commands.SetSchoolMcpBlock;

/// <summary>The master tenant blocks or unblocks one school's AI tool access (ADR-029).</summary>
[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record SetSchoolMcpBlockCommand(Guid SchoolId, bool Blocked);

public class SetSchoolMcpBlockCommandHandler(IApplicationDbContext context, ISecurityAuditLog audit)
{
    public async Task Handle(SetSchoolMcpBlockCommand request, CancellationToken cancellationToken)
    {
        var school = await context.Schools.FirstOrDefaultAsync(s => s.PublicId == request.SchoolId && !s.IsMaster, cancellationToken)
            ?? throw new NotFoundException(request.SchoolId.ToString(), nameof(School));

        school.SetMcpBlocked(request.Blocked);
        await context.SaveChangesAsync(cancellationToken);
        await audit.WriteAsync(
            SecurityAuditEventType.McpSettingChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(School),
            targetId: school.PublicId.ToString(),
            details: $$"""{"setting":"block","blocked":{{(request.Blocked ? "true" : "false")}}}""");
    }
}
