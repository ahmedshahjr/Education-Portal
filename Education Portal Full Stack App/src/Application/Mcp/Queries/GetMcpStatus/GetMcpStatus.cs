using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Queries.GetMcpStatus;

/// <summary>Whether AI tool access is on for the host's school, and what keeps it off.</summary>
[Authorize(Module = ModuleCode.UsersRoles, Right = AccessRight.View)]
public record GetMcpStatusQuery;

public class GetMcpStatusQueryHandler(IApplicationDbContext context, ICurrentTenant tenant)
{
    public async Task<McpStatusDto> Handle(GetMcpStatusQuery request, CancellationToken cancellationToken)
    {
        var schoolId = tenant.SchoolId;
        var school = await context.Schools.AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => new { s.McpEnabled, s.McpBlocked })
            .SingleAsync(cancellationToken);
        var global = await context.Schools.AnyAsync(s => s.IsMaster && s.McpEnabled, cancellationToken);

        return new McpStatusDto(school.McpEnabled, global, school.McpBlocked);
    }
}
