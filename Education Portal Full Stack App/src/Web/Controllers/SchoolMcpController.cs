using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Commands.SetSchoolMcpBlock;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

[Route("api/Schools/{schoolId:guid}/mcp")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class SchoolMcpController(IRequestRules rules, SetSchoolMcpBlockCommandHandler setSchoolMcpBlock) : ApiControllerBase
{
    [HttpPut]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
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
