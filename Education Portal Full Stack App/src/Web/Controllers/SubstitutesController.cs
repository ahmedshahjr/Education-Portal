using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Timetable.Commands.AssignSubstitute;
using EducationPortal.Application.Timetable.Commands.CancelSubstitute;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Application.Timetable.Queries.GetSubstituteCandidates;
using EducationPortal.Application.Timetable.Queries.GetSubstitutionPeriods;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Substitute teaching (EDP-60): the lessons of teachers on approved leave, and the cover assigned for each day.</summary>
[Route("api/Substitutes")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class SubstitutesController(
    IRequestRules rules,
    GetSubstitutionPeriodsQueryHandler getPeriods,
    GetSubstituteCandidatesQueryHandler getCandidates,
    AssignSubstituteCommandHandler assign,
    CancelSubstituteCommandHandler cancel) : ApiControllerBase
{
    [HttpGet("periods")]
    [EndpointSummary("List the lessons of absent teachers")]
    [EndpointDescription("Returns the lessons whose teacher is on approved leave in a date range, each uncovered or covered by a substitute. Needs the Timetable module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<SubstitutionPeriodDto>>> GetPeriods(DateOnly from, DateOnly to, Guid? campusId, bool uncoveredOnly, CancellationToken cancellationToken)
    {
        var query = new GetSubstitutionPeriodsQuery { From = from, To = to, CampusId = campusId, UncoveredOnly = uncoveredOnly };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getPeriods.Handle(query, cancellationToken));
    }

    [HttpGet("candidates")]
    [EndpointSummary("List the teachers who can cover a lesson")]
    [EndpointDescription("Returns the substitute-eligible teachers free at the lesson's time on a date, fewest weekly lessons first. Needs the Timetable module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<SubstituteCandidateDto>>> GetCandidates(Guid slotId, DateOnly date, CancellationToken cancellationToken)
    {
        var query = new GetSubstituteCandidatesQuery { SlotId = slotId, Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getCandidates.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Assign a substitute to a lesson")]
    [EndpointDescription("Covers one lesson for one date with a free, eligible teacher while the lesson's teacher is on approved leave. The weekly timetable is not changed. Needs the Timetable module and the Create right.")]
    public async Task<ActionResult<Guid>> Assign(AssignSubstituteCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await assign.Handle(command, cancellationToken));
    }

    [HttpPost("{id:guid}/cancel")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Cancel a substitute assignment")]
    [EndpointDescription("Cancels a covering assignment with a reason. The row is kept. Needs the Timetable module and the Edit right.")]
    public async Task<IActionResult> Cancel(Guid id, CancelSubstituteCommand command, CancellationToken cancellationToken)
    {
        var request = command with { Id = id };
        await rules.CheckAsync(request, cancellationToken);
        await cancel.Handle(request, cancellationToken);
        return NoContent();
    }
}
