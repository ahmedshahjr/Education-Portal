using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Commands.SetSchoolMcp;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Application.Mcp.Queries.GetMcpStatus;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>A school's own switch for AI tool access (ADR-029).</summary>
[Route("api/McpSettings")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class McpSettingsController(
    IRequestRules rules,
    GetMcpStatusQueryHandler getMcpStatus,
    SetSchoolMcpCommandHandler setSchoolMcp) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("Get AI tool access")]
    [EndpointDescription("Returns the school's switch and whether the platform allows access.")]
    public async Task<ActionResult<McpStatusDto>> GetMcpStatus(CancellationToken cancellationToken)
    {
        var query = new GetMcpStatusQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMcpStatus.Handle(query, cancellationToken));
    }

    [HttpPut]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Switch AI tool access for the school")]
    [EndpointDescription("Switches the school's AI tool access on or off at once.")]
    public async Task<IActionResult> SetSchoolMcp(SetSchoolMcpCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await setSchoolMcp.Handle(command, cancellationToken);
        return NoContent();
    }
}
