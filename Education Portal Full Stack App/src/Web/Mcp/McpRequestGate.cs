using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Web.Mcp;

/// <summary>
/// What is refused before any token is read: another method than POST, a foreign Origin (DNS rebinding), the platform
/// switch off and a body over the limit (ADR-029 section 6).
/// </summary>
public sealed class McpRequestGate(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IApplicationDbContext database)
    {
        if (!HttpMethods.IsPost(context.Request.Method))
        {
            context.Response.Headers.Allow = HttpMethods.Post;
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            return;
        }

        if (!IsOwnOrigin(context.Request))
        {
            await McpRefusal.WriteAsync(context, StatusCodes.Status403Forbidden, "FOREIGN_ORIGIN");
            return;
        }

        if (!await database.McpPlatformSettings.AnyAsync(s => s.IsEnabled, context.RequestAborted))
        {
            await McpRefusal.WriteAsync(context, StatusCodes.Status503ServiceUnavailable, "MCP_UNAVAILABLE");
            return;
        }

        if (!await FitsAsync(context.Request, context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return;
        }

        await next(context);
    }

    /// <summary>Reads the body into memory up to the limit, so one sent without a length is refused the same way.</summary>
    private static async Task<bool> FitsAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (request.ContentLength > McpEndpoint.MaxBodyBytes)
        {
            return false;
        }

        var body = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = await request.Body.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (body.Length + read > McpEndpoint.MaxBodyBytes)
            {
                return false;
            }

            body.Write(buffer, 0, read);
        }

        body.Position = 0;
        request.Body = body;
        return true;
    }

    private static bool IsOwnOrigin(HttpRequest request)
    {
        var origin = request.Headers.Origin.ToString();
        return origin.Length == 0
            || string.Equals(origin, $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase);
    }
}
