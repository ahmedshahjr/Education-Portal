using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Application.StudentPortal.Queries.GetMyTimetable;
using EducationPortal.Application.Timetable.Common;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The student's own view of the school portal (EDP-64). Read only; a student sees only their own records.</summary>
[Route("api/StudentPortal")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StudentPortalController(
    IRequestRules rules,
    GetMyPublishedResultsQueryHandler getMyPublishedResults,
    GetMyTimetableQueryHandler getMyTimetable) : ApiControllerBase
{
    [HttpGet("me/results")]
    [EndpointSummary("List my published results")]
    [EndpointDescription("Returns the signed-in student's approved marks in published exam terms, per term with total and percentage. Needs the Exams module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyTermResultDto>>> GetMyPublishedResults(CancellationToken cancellationToken)
    {
        var query = new GetMyPublishedResultsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyPublishedResults.Handle(query, cancellationToken));
    }

    [HttpGet("me/timetable")]
    [EndpointSummary("List my timetable")]
    [EndpointDescription("Returns the timetable lessons of the signed-in student's own courses. Needs the Timetable module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<TimetableSlotDto>>> GetMyTimetable(CancellationToken cancellationToken)
    {
        var query = new GetMyTimetableQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyTimetable.Handle(query, cancellationToken));
    }
}
