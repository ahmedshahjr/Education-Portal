using System.Text.Json;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Tools;

/// <summary>
/// One AI tool (docs/specs/mcp-v1-tool-catalog.md): its fixed name and description, the scopes it needs, and the use case
/// request whose module and right rules it runs under.
/// </summary>
public interface IMcpTool
{
    string Name { get; }

    string Title { get; }

    string Description { get; }

    /// <summary>Needed on top of <c>mcp:read</c>, which every tool needs.</summary>
    IReadOnlyList<McpScope> ExtraScopes { get; }

    Type RequestType { get; }

    /// <summary>False for a tool that writes, so a client can ask its user first.</summary>
    bool IsReadOnly => true;

    /// <summary>The JSON Schema of the arguments.</summary>
    JsonElement InputSchema { get; }

    Task<object> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments, CancellationToken cancellationToken);
}
