using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Web.Mcp;

/// <summary>After the token is verified: its owner must still be staff, the school must be on, and the limits hold.</summary>
public sealed class McpAccessGate(RequestDelegate next, McpRateLimits limits)
{
    public async Task InvokeAsync(
        HttpContext context,
        IMcpCaller caller,
        ICurrentTenant tenant,
        IApiTokenOwnerRule ownerRule,
        IMcpSwitches switches,
        ISecurityAuditLog audit)
    {
        // Without a token the authorization middleware has already answered 401.
        if (caller.Token is not { } token)
        {
            await next(context);
            return;
        }

        try
        {
            await ownerRule.EnsureStaffAsync(context.RequestAborted);
        }
        catch (ForbiddenAccessException)
        {
            context.Response.Headers.WWWAuthenticate = "Bearer";
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        if (!await switches.IsAllowedAsync(tenant.SchoolId, context.RequestAborted))
        {
            await audit.WriteAsync(
                SecurityAuditEventType.McpAccessRefused, SecurityAuditOutcome.Failure, targetType: "ApiToken", targetId: token.TokenId.ToString());
            await McpRefusal.WriteAsync(context, StatusCodes.Status403Forbidden, "MCP_DISABLED");
            return;
        }

        if (!limits.TryAcquire(token.TokenId, tenant.SchoolId))
        {
            context.Response.Headers.RetryAfter = "60";
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            return;
        }

        await next(context);
    }
}
