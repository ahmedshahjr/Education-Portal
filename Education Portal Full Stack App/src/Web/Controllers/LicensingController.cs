using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Licensing.Commands.SetOfflineDeployment;
using EducationPortal.Application.Licensing.Commands.UploadLicenseLease;
using EducationPortal.Application.Licensing.Common;
using EducationPortal.Application.Licensing.Queries.GetLicenseStatus;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Offline licence leases (EDP-21): the status of a school, the upload of a signed lease, and the offline switch.</summary>
[Route("api/Licensing")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class LicensingController(
    IRequestRules rules,
    GetLicenseStatusQueryHandler getStatus,
    UploadLicenseLeaseCommandHandler uploadLease,
    SetOfflineDeploymentCommandHandler setOfflineDeployment) : ApiControllerBase
{
    [HttpGet("status")]
    [EndpointSummary("Read the licence status of the school")]
    [EndpointDescription("Returns whether the school is restricted to read-only and the lease in force. The master tenant names the school with schoolId.")]
    public async Task<ActionResult<LicenseStatusDto>> GetStatus(Guid? schoolId, CancellationToken cancellationToken)
    {
        var query = new GetLicenseStatusQuery { SchoolId = schoolId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getStatus.Handle(query, cancellationToken));
    }

    [HttpPost("lease")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Upload a renewed licence lease")]
    [EndpointDescription("Verifies a signed ES256 lease for this school and makes it the lease in force. Allowed while the school is restricted.")]
    public async Task<IActionResult> UploadLease(UploadLicenseLeaseCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await uploadLease.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPut("offline-deployment")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Switch a school to offline deployment")]
    [EndpointDescription("Turns offline deployment on or off for a school. Master tenant only.")]
    public async Task<IActionResult> SetOfflineDeployment(Guid? schoolId, SetOfflineDeploymentCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        await setOfflineDeployment.Handle(request, cancellationToken);
        return NoContent();
    }
}
