using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Dashboard.Commands.RecordDashboardExport;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The school dashboard: live KPI cards, each shown only where the user may see it (EDP-50).</summary>
[Route("api/Dashboard")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class DashboardController(IRequestRules rules, GetDashboardKpisQueryHandler getKpis, RecordDashboardExportCommandHandler recordExport) : ApiControllerBase
{
    [HttpGet("kpis")]
    [EndpointSummary("Read the live KPI cards of the dashboard")]
    [EndpointDescription("Returns the KPI cards the signed-in user may see, for the school's enabled modules, the user's View rights and assigned campuses. Optionally for one campus and a period (fees collected).")]
    public async Task<ActionResult<DashboardKpisDto>> GetKpis(
        [FromQuery] Guid? campusId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] DashboardView view,
        CancellationToken cancellationToken)
    {
        var query = new GetDashboardKpisQuery { CampusId = campusId, FromDate = fromDate, ToDate = toDate, View = view };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getKpis.Handle(query, cancellationToken));
    }

    [HttpPost("exports")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Record a dashboard export")]
    [EndpointDescription("Writes the export of the dashboard figures to the security audit log. The app calls it before it writes the CSV or PDF file.")]
    public async Task<IActionResult> RecordExport(RecordDashboardExportCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await recordExport.Handle(command, cancellationToken);
        return NoContent();
    }
}
