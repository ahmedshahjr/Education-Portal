using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentPortal.Queries.GetMyStudentDay;
using EducationPortal.Application.Timetable.Common;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The student's own read-only portal (EDP-64). Every read is derived from the signed-in account, never from the client.</summary>
[Route("api/StudentPortal")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StudentPortalController(IRequestRules rules, GetMyStudentDayQueryHandler getMyStudentDay) : ApiControllerBase
{
    [HttpGet("my-day")]
    [EndpointSummary("My student day")]
    [EndpointDescription("Returns the signed-in student's lessons for one day, defaulting to today, for the classes the student is enrolled in. Read only. Needs the Timetable module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<TimetableSlotDto>>> GetMyStudentDay(DateOnly? date, CancellationToken cancellationToken)
    {
        var query = new GetMyStudentDayQuery { Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyStudentDay.Handle(query, cancellationToken));
    }
}
