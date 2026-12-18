using EducationPortal.Application.Common.Security;
using EducationPortal.Application.ExitClearances.Commands.ClearExitDepartment;
using EducationPortal.Application.ExitClearances.Commands.CompleteExitClearance;
using EducationPortal.Application.ExitClearances.Commands.RecheckExitClearance;
using EducationPortal.Application.ExitClearances.Commands.StartExitClearance;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.ExitClearances.Queries.GetExitClearances;
using EducationPortal.Application.ExitClearances.Queries.GetNoDuesCertificate;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The exits of staff with the 3-department clearance (EDP-54, HR &amp; Payroll module). Each action checks the module and rights first.</summary>
[Route("api/ExitClearances")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class ExitClearancesController(
    IRequestRules rules,
    GetExitClearancesQueryHandler getExits,
    StartExitClearanceCommandHandler start,
    ClearExitDepartmentCommandHandler clearDepartment,
    CompleteExitClearanceCommandHandler complete,
    RecheckExitClearanceCommandHandler recheck,
    GetNoDuesCertificateQueryHandler noDuesCertificate,
    INoDuesCertificateRenderer certificateRenderer) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the staff exits")]
    [EndpointDescription("Returns the school's exits on the campuses the user may view, newest first, with each department's sign-off. Optional campus and status. Needs the HR & Payroll module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<ExitClearanceDto>>> GetExits([FromQuery] Guid? campusId, [FromQuery] ExitClearanceStatus? status, CancellationToken cancellationToken)
    {
        var query = new GetExitClearancesQuery { CampusId = campusId, Status = status };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getExits.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Start a staff exit")]
    [EndpointDescription("Opens the clearance of a principal, teacher or staff member with a reason and exit date. One open exit per person. Needs the HR & Payroll module and the Create right on the campus.")]
    public async Task<ActionResult<Guid>> Start(StartExitClearanceCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await start.Handle(command, cancellationToken));
    }

    [HttpPost("{id:guid}/departments")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Sign off a department of an exit")]
    [EndpointDescription("Records that the Library, Inventory or Loans department has cleared the exit, with optional remarks. Needs the HR & Payroll module and the Approve right on the campus.")]
    public async Task<IActionResult> ClearDepartment(Guid id, ClearExitDepartmentCommand command, CancellationToken cancellationToken)
    {
        // The route names the exit; an id in the body is ignored.
        var request = command with { ExitId = id };
        await rules.CheckAsync(request, cancellationToken);
        await clearDepartment.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/complete")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Complete a staff exit")]
    [EndpointDescription("The principal's final sign-off. Refused until all three departments have cleared, and once only. Needs the HR & Payroll module and the Approve right on the campus.")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        var request = new CompleteExitClearanceCommand { ExitId = id };
        await rules.CheckAsync(request, cancellationToken);
        await complete.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/recheck")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Re-check the automatic departments of an exit")]
    [EndpointDescription("Clears the Library and Inventory departments once the person has no open loan or asset. Needs the HR & Payroll module and the Create right on the campus.")]
    public async Task<IActionResult> Recheck(Guid id, CancellationToken cancellationToken)
    {
        var request = new RecheckExitClearanceCommand { ExitId = id };
        await rules.CheckAsync(request, cancellationToken);
        await recheck.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/no-dues-certificate")]
    [Produces("application/pdf")]
    [EndpointSummary("The No-Dues certificate of a staff exit")]
    [EndpointDescription("The PDF of the certificate, once the Library, Inventory and Loans departments have all cleared the exit. Needs the HR & Payroll module and the View right on the exit's campus.")]
    public async Task<IActionResult> GetNoDuesCertificate(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetNoDuesCertificateQuery { ExitId = id };
        await rules.CheckAsync(query, cancellationToken);
        var content = await noDuesCertificate.Handle(query, cancellationToken);
        return File(certificateRenderer.Render(content), "application/pdf", "no-dues-certificate.pdf");
    }
}
