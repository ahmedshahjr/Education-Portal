using EducationPortal.Application.Admissions.Queries.GetProvisionalEnrolments;
using EducationPortal.Application.Common.Security;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Children enrolled as provisional, with their document deadlines (EDP-29). Each action checks the module and rights first.</summary>
[Route("api/Admissions")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class ProvisionalEnrolmentsController(
    IRequestRules rules,
    GetProvisionalEnrolmentsQueryHandler getProvisional) : ApiControllerBase
{
    [HttpGet("provisional")]
    [ProducesResponseType<List<ProvisionalEnrolmentDto>>(StatusCodes.Status200OK)]
    [EndpointSummary("List the provisional children on a campus")]
    [EndpointDescription("Needs the Admissions module and the View right on the campus.")]
    public async Task<IActionResult> GetProvisional([FromQuery] Guid campusId, CancellationToken cancellationToken)
    {
        var request = new GetProvisionalEnrolmentsQuery { CampusId = campusId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await getProvisional.Handle(request, cancellationToken));
    }
}
