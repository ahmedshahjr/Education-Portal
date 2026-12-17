using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using Microsoft.AspNetCore.Mvc;
using EducationPortal.Web.Filters;

namespace EducationPortal.Web.Controllers;

/// <summary>Households of the school and the placing of students in them (Students module, EDP-31). Each action checks the module and rights first.</summary>
[Route("api/Households")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class HouseholdsController(
    IRequestRules rules,
    CreateHouseholdCommandHandler createHousehold,
    LinkStudentToHouseholdCommandHandler linkStudentToHousehold) : ApiControllerBase
{
    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Create a household")]
    [EndpointDescription("Creates a household of the current school with a code unique within the school. Needs the Students module and the Create right.")]
    public async Task<ActionResult<Guid>> CreateHousehold(CreateHouseholdCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await createHousehold.Handle(command, cancellationToken));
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
}
