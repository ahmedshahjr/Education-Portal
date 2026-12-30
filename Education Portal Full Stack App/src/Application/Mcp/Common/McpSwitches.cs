using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Common;

public interface IMcpSwitches
{
    /// <summary>Whether AI tools may reach the school now: platform on, school on, school not blocked (ADR-029).</summary>
    Task<bool> IsAllowedAsync(int schoolId, CancellationToken cancellationToken);
}

public sealed class McpSwitches(IApplicationDbContext context) : IMcpSwitches
{
    public async Task<bool> IsAllowedAsync(int schoolId, CancellationToken cancellationToken) =>
        await context.McpPlatformSettings.AnyAsync(s => s.IsEnabled, cancellationToken)
        && await context.McpSchoolSettings.AnyAsync(
            s => s.SchoolId == schoolId && s.IsEnabled && !s.IsBlockedByPlatform, cancellationToken)
        && await context.Schools.AnyAsync(s => s.Id == schoolId && !s.IsMaster && s.IsActive, cancellationToken);
}
