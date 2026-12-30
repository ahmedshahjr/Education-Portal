using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace EducationPortal.Web.Mcp;

/// <summary>The MCP server at /api/mcp (ADR-029): stateless Streamable HTTP, signed in by access token only.</summary>
public static class McpHostExtensions
{
    public static void AddMcpHost(this IHostApplicationBuilder builder)
    {
        builder.Services.AddSingleton<McpRateLimits>();
        builder.Services.AddScoped<McpSchoolLocator>();
        builder.Services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, McpTokenAuthenticationHandler>(McpEndpoint.Scheme, null);

        var perAddress = builder.Configuration.GetValue("Mcp:Limits:PerAddress", 120);
        builder.Services.Configure<RateLimiterOptions>(options => options.AddPolicy(
            McpEndpoint.AddressPolicy,
            context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = perAddress, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 })));

        builder.Services.AddMcpServer(options => options.ServerInfo = new() { Name = "education-portal", Version = "1" })
            .WithHttpTransport(options => options.Stateless = true)
            .WithListToolsHandler(McpProtocolHandlers.ListAsync)
            .WithCallToolHandler(McpProtocolHandlers.CallAsync);
    }

    /// <summary>The gates around the endpoint: before the token is read, and after it.</summary>
    public static void UseMcpRequestGate(this IApplicationBuilder app) =>
        app.UseWhen(context => context.IsMcp(), branch => branch.UseMiddleware<McpRequestGate>());

    public static void UseMcpAccessGate(this IApplicationBuilder app) =>
        app.UseWhen(context => context.IsMcp(), branch => branch.UseMiddleware<McpAccessGate>());

    public static void MapMcpServer(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapMcp(McpEndpoint.Path)
            .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = McpEndpoint.Scheme })
            .RequireRateLimiting(McpEndpoint.AddressPolicy);
}
