using EducationPortal.Application.Common.Security;
using EducationPortal.Application.TeacherPortal.Queries.GetMyTeachingDay;
using EducationPortal.Application.Timetable.Common;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The teacher's own daily workspace (EDP-18). Every read is derived from the signed-in account, never from the client.</summary>
[Route("api/TeacherPortal")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class TeacherPortalController(IRequestRules rules, GetMyTeachingDayQueryHandler getMyTeachingDay) : ApiControllerBase
{
    [HttpGet("my-day")]
    [EndpointSummary("My teaching day")]
    [EndpointDescription("Returns the signed-in teacher's lessons for one day, defaulting to today. Only the teacher's own courses are shown. Needs the Timetable module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<TimetableSlotDto>>> GetMyTeachingDay(DateOnly? date, CancellationToken cancellationToken)
    {
        var query = new GetMyTeachingDayQuery { Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyTeachingDay.Handle(query, cancellationToken));
    }
}
