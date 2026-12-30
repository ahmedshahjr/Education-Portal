using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Queries.GetMcpPlatform;

/// <summary>The global switch and each school's switch and block, for the master tenant.</summary>
[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record GetMcpPlatformQuery;

public class GetMcpPlatformQueryHandler(IApplicationDbContext context)
{
    public async Task<McpPlatformDto> Handle(GetMcpPlatformQuery request, CancellationToken cancellationToken)
    {
        var global = await context.McpPlatformSettings.AnyAsync(s => s.IsEnabled, cancellationToken);
        var schools = await context.Schools.AsNoTracking()
            .Where(s => !s.IsMaster)
            .OrderBy(s => s.Name)
            .Select(s => new McpSchoolAccessDto(
                s.PublicId,
                s.Name,
                context.McpSchoolSettings.Any(m => m.SchoolId == s.Id && m.IsEnabled),
                context.McpSchoolSettings.Any(m => m.SchoolId == s.Id && m.IsBlockedByPlatform)))
            .ToListAsync(cancellationToken);

        return new McpPlatformDto(global, schools);
    }
}
