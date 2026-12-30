using System.Text.Json;

namespace EducationPortal.Application.Mcp.Tools;

public static class McpInputSchemas
{
    /// <summary>The schema of a tool that takes nothing.</summary>
    public static readonly JsonElement None =
        JsonDocument.Parse("""{"type":"object","properties":{},"additionalProperties":false}""").RootElement.Clone();
}
