namespace EducationPortal.Web.Mcp;

public static class McpEndpoint
{
    public const string Path = "/api/mcp";

    public const string Scheme = "McpToken";

    public const string AddressPolicy = "McpAddress";

    public const long MaxBodyBytes = 64 * 1024;

    public static bool IsMcp(this HttpContext context) => context.Request.Path.StartsWithSegments(Path);
}
