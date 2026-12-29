using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Households.Commands.AutoLinkSiblings;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.DeleteHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.Households.Commands.UnlinkStudentFromHousehold;
using EducationPortal.Application.Households.Dtos;
using EducationPortal.Application.Households.Queries.GetHouseholdProfile;
using EducationPortal.Application.Households.Queries.GetHouseholds;
using Microsoft.AspNetCore.Mvc;
using EducationPortal.Web.Filters;

namespace EducationPortal.Web.Controllers;

/// <summary>Households of the school and the placing of students in them (Students module, EDP-31). Each action checks the module and rights first.</summary>
[Route("api/Households")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class HouseholdsController(
    IRequestRules rules,
    CreateHouseholdCommandHandler createHousehold,
    LinkStudentToHouseholdCommandHandler linkStudentToHousehold,
    AutoLinkSiblingsCommandHandler autoLinkSiblings,
    GetHouseholdsQueryHandler getHouseholds,
    UnlinkStudentFromHouseholdCommandHandler unlinkStudentFromHousehold,
    GetHouseholdProfileQueryHandler getHouseholdProfile,
    DeleteHouseholdCommandHandler deleteHousehold) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the households")]
    [EndpointDescription("Returns the school's households with the primary guardian (the first with legal custody), their phone and the number of linked students. Optional search (code, guardian name or phone, or student name), multiSiblingsOnly, and campusId for the households with a student on that campus. Needs the Students module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HouseholdListItemDto>>> GetHouseholds([FromQuery] string? search, [FromQuery] bool multiSiblingsOnly, [FromQuery] Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetHouseholdsQuery { Search = search, MultiSiblingsOnly = multiSiblingsOnly, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getHouseholds.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a household's profile")]
    [EndpointDescription("Returns a household's guardians with their four authority flags for each student, and its students. Needs the Students module and the View right.")]
    public async Task<ActionResult<HouseholdProfileDto>> GetHouseholdProfile(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetHouseholdProfileQuery(id);
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getHouseholdProfile.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Create a household")]
    [EndpointDescription("Creates a household of the current school with a code unique within the school. Needs the Students module and the Create right.")]
    public async Task<ActionResult<Guid>> CreateHousehold(CreateHouseholdCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await createHousehold.Handle(command, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Delete an empty household")]
    [EndpointDescription("Deletes a household that has no students; one with students is refused. Needs the Students module and the Delete right.")]
    public async Task<IActionResult> DeleteHousehold(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteHouseholdCommand(id);
        await rules.CheckAsync(command, cancellationToken);
        await deleteHousehold.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/students/{studentId:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Place a student in a household")]
    [EndpointDescription("Puts a student of the school into the household, with the reason for the change. The student must have an admission form. Needs the Students module and the Edit right.")]
    public async Task<IActionResult> PlaceStudentInHousehold(Guid id, Guid studentId, LinkStudentToHouseholdCommand command, CancellationToken cancellationToken)
    {
        // The route names the household and the student; ids in the body are ignored.
        var request = command with { HouseholdId = id, StudentId = studentId };
        await rules.CheckAsync(request, cancellationToken);
        await linkStudentToHousehold.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("students/{studentId:guid}/auto-link")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Link a student to a sibling's household")]
    [EndpointDescription("Places a student with no household into the household of a sibling with the same guardian phone. Links nothing when no sibling has a household, or when several households match. Needs the Students module and the Edit right.")]
    public async Task<ActionResult<AutoLinkSiblingsResult>> AutoLinkSiblings(Guid studentId, CancellationToken cancellationToken)
    {
        var command = new AutoLinkSiblingsCommand { StudentId = studentId };
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await autoLinkSiblings.Handle(command, cancellationToken));
    }

    [HttpPost("{id:guid}/students/{studentId:guid}/unlink")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Take a student out of a household")]
    [EndpointDescription("Removes the student from the household, with the reason for the change. Does nothing when the student is not in that household. Needs the Students module and the Edit right.")]
    public async Task<IActionResult> UnlinkStudentFromHousehold(Guid id, Guid studentId, UnlinkStudentFromHouseholdCommand command, CancellationToken cancellationToken)
    {
        // The route names the household and the student; ids in the body are ignored.
        var request = command with { HouseholdId = id, StudentId = studentId };
        await rules.CheckAsync(request, cancellationToken);
        await unlinkStudentFromHousehold.Handle(request, cancellationToken);
        return NoContent();
    }
}
