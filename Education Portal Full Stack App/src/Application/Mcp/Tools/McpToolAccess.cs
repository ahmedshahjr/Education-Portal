using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Tools;

/// <summary>Whether the request's token and its owner may use a tool now.</summary>
public interface IMcpToolAccess
{
    /// <summary>Throws what the use case itself would throw when the tool is not allowed.</summary>
    Task EnsureAsync(IMcpTool tool, CancellationToken cancellationToken);
}

public sealed class McpToolAccess(IMcpCaller caller, IRequestAuthorizer authorizer) : IMcpToolAccess
{
    public async Task EnsureAsync(IMcpTool tool, CancellationToken cancellationToken)
    {
        var scopes = caller.Token?.Scopes ?? throw new ForbiddenAccessException();
        if (!scopes.Contains(McpScope.Read) || tool.ExtraScopes.Any(scope => !scopes.Contains(scope)))
        {
            throw new ForbiddenAccessException();
        }

        await authorizer.AuthorizeAsync(tool.RequestType, cancellationToken);
    }
}
