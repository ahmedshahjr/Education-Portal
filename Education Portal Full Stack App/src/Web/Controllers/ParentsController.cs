using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Queries.GetMyChildAttendance;
using EducationPortal.Application.Parents.Queries.GetMyChildHomework;
using EducationPortal.Application.Parents.Queries.GetMyChildren;
using EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceSummary;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomework;
using EducationPortal.Application.Users.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>A parent's own view of their children. A parent sees only the students linked to them (SEC-AUTHZ-04).</summary>
[Route("api/Parents")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class ParentsController(
    IRequestRules rules,
    GetMyChildrenQueryHandler getMyChildren,
    GetMyChildAttendanceQueryHandler getMyChildAttendance,
    GetMyChildHomeworkQueryHandler getMyChildHomework) : ApiControllerBase
{
    [HttpGet("me/children")]
    [EndpointSummary("List my children")]
    [EndpointDescription("Returns the students linked to the signed-in parent, and no one else's. Needs the Students module, and the one-time password must have been changed.")]
    public async Task<ActionResult<IReadOnlyList<UserDetailsDto>>> GetMyChildren(CancellationToken cancellationToken)
    {
        var query = new GetMyChildrenQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildren.Handle(query, cancellationToken));
    }

    [HttpGet("me/children/{studentId:guid}/attendance")]
    [EndpointSummary("My child's attendance per course")]
    [EndpointDescription("Returns one linked child's attendance counts per course. Refused with 403 unless the parent is linked to the child with academic notices on. Read only. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyCourseAttendanceDto>>> GetMyChildAttendance(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildAttendanceQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildAttendance.Handle(query, cancellationToken));
    }

    [HttpGet("me/children/{studentId:guid}/homework")]
    [EndpointSummary("My child's homework")]
    [EndpointDescription("Returns the homework of one linked child's classes, soonest due first. Refused with 403 unless the parent is linked to the child with academic notices on. Read only. Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyHomeworkDto>>> GetMyChildHomework(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildHomeworkQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildHomework.Handle(query, cancellationToken));
    }
}
