using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Common;

/// <summary>Whether AI tools may reach a school now (ADR-029): the global switch, the school's switch and no block.</summary>
public interface IMcpSwitches
{
    Task<bool> IsAllowedAsync(int schoolId, CancellationToken cancellationToken);
}

/// <inheritdoc cref="IMcpSwitches"/>
/// <remarks>Read from the database each time, so switching off takes effect on the next call.</remarks>
public sealed class McpSwitches(IApplicationDbContext context) : IMcpSwitches
{
    public async Task<bool> IsAllowedAsync(int schoolId, CancellationToken cancellationToken) =>
        await context.Schools.AnyAsync(s => s.IsMaster && s.McpEnabled, cancellationToken)
        && await context.Schools.AnyAsync(s => s.Id == schoolId && !s.IsMaster && s.IsActive && s.McpEnabled && !s.McpBlocked, cancellationToken);
}
