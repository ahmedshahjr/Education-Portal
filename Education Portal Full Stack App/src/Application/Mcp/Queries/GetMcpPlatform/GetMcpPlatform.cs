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
        var global = await context.Schools.AnyAsync(s => s.IsMaster && s.McpEnabled, cancellationToken);
        var schools = await context.Schools.AsNoTracking()
            .Where(s => !s.IsMaster)
            .OrderBy(s => s.Name)
            .Select(s => new McpSchoolAccessDto(s.PublicId, s.Name, s.McpEnabled, s.McpBlocked))
            .ToListAsync(cancellationToken);

        return new McpPlatformDto(global, schools);
    }
}
