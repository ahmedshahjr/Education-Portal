using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Commands.SetGlobalMcp;
using EducationPortal.Application.Mcp.Commands.SetSchoolMcpBlock;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Application.Mcp.Queries.GetMcpPlatform;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The master tenant's switches for AI tool access (ADR-029).</summary>
[Route("api/McpPlatform")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class McpPlatformController(
    IRequestRules rules,
    GetMcpPlatformQueryHandler getMcpPlatform,
    SetGlobalMcpCommandHandler setGlobalMcp,
    SetSchoolMcpBlockCommandHandler setSchoolMcpBlock) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("Get AI tool access of all schools")]
    [EndpointDescription("Master tenant only.")]
    public async Task<ActionResult<McpPlatformDto>> GetMcpPlatform(CancellationToken cancellationToken)
    {
        var query = new GetMcpPlatformQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMcpPlatform.Handle(query, cancellationToken));
    }

    [HttpPut]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Switch AI tool access for the platform")]
    [EndpointDescription("Master tenant only. Off stops every school at once.")]
    public async Task<IActionResult> SetGlobalMcp(SetGlobalMcpCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await setGlobalMcp.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPut("schools/{schoolId:guid}")]
    [ValidateAntiforgeryToken]
    [EndpointSummary("Block or unblock a school's AI tool access")]
    [EndpointDescription("Master tenant only.")]
    public async Task<IActionResult> SetSchoolMcpBlock(Guid schoolId, SetSchoolMcpBlockCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        await setSchoolMcpBlock.Handle(request, cancellationToken);
        return NoContent();
    }
}
