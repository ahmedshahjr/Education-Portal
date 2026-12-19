using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The school dashboard: live KPI cards, each shown only where the user may see it (EDP-50).</summary>
[Route("api/Dashboard")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class DashboardController(IRequestRules rules, GetDashboardKpisQueryHandler getKpis) : ApiControllerBase
{
    [HttpGet("kpis")]
    [EndpointSummary("Read the live KPI cards of the dashboard")]
    [EndpointDescription("Returns the KPI cards the signed-in user may see, for the school's enabled modules, the user's View rights and assigned campuses. Optionally for one campus.")]
    public async Task<ActionResult<DashboardKpisDto>> GetKpis([FromQuery] Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetDashboardKpisQuery { CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getKpis.Handle(query, cancellationToken));
    }
}
