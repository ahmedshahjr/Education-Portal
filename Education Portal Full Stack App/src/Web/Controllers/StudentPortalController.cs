using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentPortal.Commands.SubmitMyHomework;
using EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceSummary;
using EducationPortal.Application.StudentPortal.Queries.GetMyClubs;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomework;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Application.StudentPortal.Queries.GetMyStudentDay;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The student's own view of the school portal (EDP-64). Read only; a student sees only their own records.</summary>
[Route("api/StudentPortal")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StudentPortalController(
    IRequestRules rules,
    GetMyPublishedResultsQueryHandler getMyPublishedResults,
    GetMyStudentDayQueryHandler getMyStudentDay,
    GetMyAttendanceSummaryQueryHandler getMyAttendanceSummary,
    GetMyHomeworkQueryHandler getMyHomework,
    GetMyClubsQueryHandler getMyClubs,
    SubmitMyHomeworkCommandHandler submitMyHomework) : ApiControllerBase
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

    [HttpGet("my-day")]
    [EndpointSummary("My student day")]
    [EndpointDescription("Returns the signed-in student's lessons for one day, defaulting to today, for the classes the student is enrolled in. Read only. Needs the Timetable module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<TimetableSlotDto>>> GetMyStudentDay(DateOnly? date, CancellationToken cancellationToken)
    {
        var query = new GetMyStudentDayQuery { Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyStudentDay.Handle(query, cancellationToken));
    }

    [HttpGet("me/attendance")]
    [EndpointSummary("My attendance per course")]
    [EndpointDescription("Returns the signed-in student's attendance counts and percentage for each course, from the saved daily registers. Read only. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyCourseAttendanceDto>>> GetMyAttendance(CancellationToken cancellationToken)
    {
        var query = new GetMyAttendanceSummaryQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyAttendanceSummary.Handle(query, cancellationToken));
    }

    [HttpGet("me/homework")]
    [EndpointSummary("My homework")]
    [EndpointDescription("Returns the homework published to the classes the signed-in student is enrolled in, soonest due first. Read only. Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyHomeworkDto>>> GetMyHomework(CancellationToken cancellationToken)
    {
        var query = new GetMyHomeworkQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyHomework.Handle(query, cancellationToken));
    }

    [HttpGet("me/clubs")]
    [EndpointSummary("My clubs")]
    [EndpointDescription("Returns the clubs the signed-in student is a member of, by name. Read only. Needs the Clubs module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyClubDto>>> GetMyClubs(CancellationToken cancellationToken)
    {
        var query = new GetMyClubsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyClubs.Handle(query, cancellationToken));
    }

    [HttpPost("me/homework/{assignmentId:guid}/submit")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Mark my homework as handed in")]
    [EndpointDescription("Records that the signed-in student has handed in one of their class's assignments. Marking it again keeps the first time. Needs the LMS module and the View right.")]
    public async Task<IActionResult> SubmitMyHomework(Guid assignmentId, CancellationToken cancellationToken)
    {
        var command = new SubmitMyHomeworkCommand { AssignmentId = assignmentId };
        await rules.CheckAsync(command, cancellationToken);
        await submitMyHomework.Handle(command, cancellationToken);
        return NoContent();
    }
}
