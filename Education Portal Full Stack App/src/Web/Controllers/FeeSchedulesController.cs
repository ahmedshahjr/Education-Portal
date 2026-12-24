using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Commands.CloneFeeSchedules;
using EducationPortal.Application.Fees.Commands.CreateFeeSchedule;
using EducationPortal.Application.Fees.Commands.UpdateFeeSchedule;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeSchedules;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>A school's fee schedules per grade, campus and year (Fees module, EDP-39).</summary>
[Route("api/FeeSchedules")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class FeeSchedulesController(
    IRequestRules rules,
    GetFeeSchedulesQueryHandler getSchedules,
    CreateFeeScheduleCommandHandler createSchedule,
    UpdateFeeScheduleCommandHandler updateSchedule,
    CloneFeeSchedulesCommandHandler cloneSchedules) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the fee schedules")]
    [EndpointDescription("Returns the fee schedules of the campuses the user may see, with the currency of the school. Needs the Fees module with the View right.")]
    public async Task<ActionResult<IReadOnlyList<FeeScheduleDto>>> GetFeeSchedules([FromQuery] GetFeeSchedulesQuery query, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getSchedules.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Set a fee schedule")]
    [EndpointDescription("Sets the amount of a fee head for one grade in one campus and year. Needs the Fees module with the Create right on the campus.")]
    public async Task<ActionResult<Guid>> CreateFeeSchedule(CreateFeeScheduleCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await createSchedule.Handle(command, cancellationToken));
    }

    [HttpPost("clone")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Clone fee schedules to the next year")]
    [EndpointDescription("Copies the fee schedules of one campus from one academic year to another. Existing schedules in the new year are kept. Needs the Fees module with the Create right on the campus.")]
    public async Task<ActionResult<int>> CloneFeeSchedules(CloneFeeSchedulesCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await cloneSchedules.Handle(command, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Change a fee schedule")]
    [EndpointDescription("Changes the amount, due day, late fines and sibling discount. Affects future billing runs only. Needs the Fees module with the Edit right on the campus.")]
    public async Task<IActionResult> UpdateFeeSchedule(Guid id, UpdateFeeScheduleCommand command, CancellationToken cancellationToken)
    {
        var request = command with { ScheduleId = id };
        await rules.CheckAsync(request, cancellationToken);
        await updateSchedule.Handle(request, cancellationToken);
        return NoContent();
    }
}
