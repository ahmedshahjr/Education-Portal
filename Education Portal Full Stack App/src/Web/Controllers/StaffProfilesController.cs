using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.StaffProfiles.Commands.DecideIbanChange;
using EducationPortal.Application.StaffProfiles.Commands.UnmaskStaffSecureField;
using EducationPortal.Application.StaffProfiles.Queries.GetIbanChanges;
using EducationPortal.Application.StaffProfiles.Commands.DecideSalaryChange;
using EducationPortal.Application.StaffProfiles.Commands.RequestSalaryChange;
using EducationPortal.Application.StaffProfiles.Commands.SetStaffAllowance;
using EducationPortal.Application.StaffProfiles.Commands.SetStaffSecureDetails;
using EducationPortal.Application.StaffProfiles.Commands.UpdateStaffProfile;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffProfile;
using EducationPortal.Application.StaffProfiles.Queries.GetSalaryChanges;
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
    SetStaffSecureDetailsCommandHandler setSecureDetails,
    UpdateStaffProfileCommandHandler updateStaffProfile,
    SetStaffAllowanceCommandHandler setAllowance,
    RequestSalaryChangeCommandHandler requestSalaryChange,
    DecideSalaryChangeCommandHandler decideSalaryChange,
    GetSalaryChangesQueryHandler getSalaryChanges,
    GetIbanChangesQueryHandler getIbanChanges,
    DecideIbanChangeCommandHandler decideIbanChange,
    UnmaskStaffSecureFieldCommandHandler unmaskField) : ApiControllerBase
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

    [HttpPut("{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Edit a staff profile")]
    [EndpointDescription("Changes the contract, dates and track fields of a staff profile. The person, campus, code and track stay as they are. Needs the HR & Payroll module and the Edit right on the member's campus.")]
    public async Task<IActionResult> UpdateStaffProfile(Guid id, [FromBody] UpdateStaffProfileCommand body, CancellationToken cancellationToken)
    {
        var command = body with { Id = id };
        await rules.CheckAsync(command, cancellationToken);
        await updateStaffProfile.Handle(command, cancellationToken);
        return NoContent();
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

    [HttpPut("{id:guid}/allowance")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Set a staff member's monthly allowance")]
    [EndpointDescription("Sets the monthly allowance added to basic pay in payroll runs prepared after the change. Zero removes it. Needs the HR & Payroll module and the Edit right on the member's campus.")]
    public async Task<IActionResult> SetAllowance(Guid id, [FromBody] SetStaffAllowanceCommand body, CancellationToken cancellationToken)
    {
        var command = body with { Id = id };
        await rules.CheckAsync(command, cancellationToken);
        await setAllowance.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/salary-changes")]
    [EndpointSummary("List a staff member's salary change requests")]
    [EndpointDescription("Returns the salary change requests of one staff member, newest first, without the approver's identity. Needs the HR & Payroll module and the View right on the member's campus.")]
    public async Task<ActionResult<IReadOnlyList<SalaryChangeDto>>> GetSalaryChanges(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetSalaryChangesQuery { StaffId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getSalaryChanges.Handle(query, cancellationToken));
    }

    [HttpPost("{id:guid}/salary-changes")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Request a salary change")]
    [EndpointDescription("Requests a new monthly salary for a staff member. A second person with the Approve right must approve it (owner dual control). Needs the HR & Payroll module and the Edit right on the member's campus.")]
    public async Task<ActionResult<Guid>> RequestSalaryChange(Guid id, [FromBody] RequestSalaryChangeCommand body, CancellationToken cancellationToken)
    {
        var command = body with { StaffId = id };
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await requestSalaryChange.Handle(command, cancellationToken));
    }

    [HttpPost("salary-changes/{changeId:guid}/decision")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve or reject a salary change")]
    [EndpointDescription("Approves or rejects a pending salary change. The person who requested it cannot decide it. Needs the HR & Payroll module and the Approve right on the member's campus.")]
    public async Task<IActionResult> DecideSalaryChange(Guid changeId, [FromBody] DecideSalaryChangeCommand body, CancellationToken cancellationToken)
    {
        var command = body with { ChangeId = changeId };
        await rules.CheckAsync(command, cancellationToken);
        await decideSalaryChange.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/iban-changes")]
    [EndpointSummary("List a staff member's bank account change requests")]
    [EndpointDescription("Returns the requests, newest first, with the last four characters only. Needs the HR & Payroll module and the View right on the member's campus.")]
    public async Task<ActionResult<IReadOnlyList<IbanChangeDto>>> GetIbanChanges(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetIbanChangesQuery { StaffId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getIbanChanges.Handle(query, cancellationToken));
    }

    [HttpPost("iban-changes/{changeId:guid}/decision")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve or reject a bank account change")]
    [EndpointDescription("Approves or rejects a pending change. The person who requested it cannot decide it. Needs the HR & Payroll module and the Approve right on the member's campus.")]
    public async Task<IActionResult> DecideIbanChange(Guid changeId, [FromBody] DecideIbanChangeCommand body, CancellationToken cancellationToken)
    {
        var command = body with { ChangeId = changeId };
        await rules.CheckAsync(command, cancellationToken);
        await decideIbanChange.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/unmask")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Reveal a staff member's staff id or bank account")]
    [EndpointDescription("Returns one masked value and records the reveal in the security audit log. Needs the HR & Payroll module and the Unmask right on the member's campus.")]
    public async Task<ActionResult<string>> Unmask(Guid id, [FromBody] UnmaskStaffSecureFieldCommand body, CancellationToken cancellationToken)
    {
        var command = body with { Id = id };
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await unmaskField.Handle(command, cancellationToken));
    }
}
