using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Common;

/// <summary>What a token allows beyond its owner's own rights. It only ever narrows them.</summary>
public sealed record McpTokenContext(Guid TokenId, IReadOnlyList<McpScope> Scopes, IReadOnlyList<int> CampusIds);

/// <summary>The access token of the current request, or null on every request that is not made with one.</summary>
public interface IMcpCaller
{
    McpTokenContext? Token { get; }

    void Set(McpTokenContext token);
}

public sealed class McpCaller : IMcpCaller
{
    public McpTokenContext? Token { get; private set; }

    public void Set(McpTokenContext token) => Token = token;
}
