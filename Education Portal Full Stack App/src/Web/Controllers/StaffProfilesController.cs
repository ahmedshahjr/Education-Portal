using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.StaffProfiles.Commands.SetStaffSecureDetails;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffProfile;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffProfiles;
using EducationPortal.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using EducationPortal.Web.Filters;

namespace EducationPortal.Web.Controllers;

/// <summary>The staff directory and onboarding of the school's staff on the teaching or non-teaching track (EDP-52). Each action checks the module, the rights and the campus first.</summary>
[Route("api/StaffProfiles")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StaffProfilesController(
    IRequestRules rules,
    OnboardStaffCommandHandler onboardStaff,
    GetStaffProfilesQueryHandler getStaffProfiles,
    GetStaffProfileQueryHandler getStaffProfile,
    SetStaffSecureDetailsCommandHandler setSecureDetails) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the staff directory")]
    [EndpointDescription("Returns the staff of the campuses the user may see, sorted by name, with an optional track and campus filter. Needs the HR & Payroll module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<StaffProfileListItemDto>>> GetStaffProfiles([FromQuery] StaffTrack? track, [FromQuery] Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetStaffProfilesQuery { Track = track, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getStaffProfiles.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a staff profile")]
    [EndpointDescription("Returns one staff member's profile. Needs the HR & Payroll module, the View right and the member's campus.")]
    public async Task<ActionResult<StaffProfileDto>> GetStaffProfile(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetStaffProfileQuery { Id = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getStaffProfile.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Onboard a staff member")]
    [EndpointDescription("Creates the staff profile of a teacher or other staff member on one track: teaching or non-teaching, never both. Returns the new profile's id. Needs the HR & Payroll module and the Create right on the campus.")]
    public async Task<ActionResult<Guid>> OnboardStaff(OnboardStaffCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await onboardStaff.Handle(command, cancellationToken));
    }

    [HttpPut("{id:guid}/secure-details")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Set a staff member's regional staff id and bank account")]
    [EndpointDescription("Encrypts and stores the regional staff id and the IBAN of one staff member. Only the last four characters are returned afterwards. Needs the HR & Payroll module and the Edit right on the member's campus.")]
    public async Task<IActionResult> SetSecureDetails(Guid id, [FromBody] SetStaffSecureDetailsCommand body, CancellationToken cancellationToken)
    {
        var command = body with { Id = id };
        await rules.CheckAsync(command, cancellationToken);
        await setSecureDetails.Handle(command, cancellationToken);
        return NoContent();
    }
}
