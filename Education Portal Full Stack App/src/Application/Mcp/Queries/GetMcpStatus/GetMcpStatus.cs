using EducationPortal.Domain.Constants;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Queries.GetMcpStatus;

/// <summary>Whether AI tool access is on for the host's school, and what keeps it off.</summary>
[Authorize(Roles = Roles.Administrator)]
public record GetMcpStatusQuery;

public class GetMcpStatusQueryHandler(IApplicationDbContext context, ICurrentTenant tenant)
{
    public async Task<McpStatusDto> Handle(GetMcpStatusQuery request, CancellationToken cancellationToken)
    {
        var schoolId = tenant.SchoolId;
        var setting = await context.McpSchoolSettings.AsNoTracking()
            .Where(s => s.SchoolId == schoolId)
            .Select(s => new { s.IsEnabled, s.IsBlockedByPlatform })
            .FirstOrDefaultAsync(cancellationToken);
        var global = await context.McpPlatformSettings.AnyAsync(s => s.IsEnabled, cancellationToken);

        return new McpStatusDto(setting?.IsEnabled ?? false, global, setting?.IsBlockedByPlatform ?? false);
    }
}
