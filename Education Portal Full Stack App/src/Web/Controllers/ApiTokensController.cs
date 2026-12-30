using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Commands.CreateApiToken;
using EducationPortal.Application.Mcp.Commands.RevokeApiToken;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Application.Mcp.Queries.GetApiTokens;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The access tokens that let AI tools read the school's data over MCP (ADR-029).</summary>
[Route("api/ApiTokens")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class ApiTokensController(
    IRequestRules rules,
    GetApiTokensQueryHandler getApiTokens,
    CreateApiTokenCommandHandler createApiToken,
    RevokeApiTokenCommandHandler revokeApiToken) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List access tokens")]
    [EndpointDescription("Returns the school's MCP access tokens (an administrator sees all, others their own), never the secret.")]
    public async Task<ActionResult<IReadOnlyList<ApiTokenDto>>> GetApiTokens(CancellationToken cancellationToken)
    {
        var query = new GetApiTokensQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getApiTokens.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Create an access token")]
    [EndpointDescription("Creates a token that acts as the signed-in account. The token is in this response only.")]
    public async Task<ActionResult<CreatedApiTokenDto>> CreateApiToken(CreateApiTokenCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await createApiToken.Handle(command, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ValidateAntiforgeryToken]
    [EndpointSummary("Revoke an access token")]
    [EndpointDescription("Ends a token at once. Its owner or a school administrator may do it.")]
    public async Task<IActionResult> RevokeApiToken(Guid id, CancellationToken cancellationToken)
    {
        var command = new RevokeApiTokenCommand(id);
        await rules.CheckAsync(command, cancellationToken);
        await revokeApiToken.Handle(command, cancellationToken);
        return NoContent();
    }
}
