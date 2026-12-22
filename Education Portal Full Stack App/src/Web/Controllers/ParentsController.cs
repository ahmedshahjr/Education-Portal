using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Queries.GetMyChildAttendance;
using EducationPortal.Application.Parents.Queries.GetMyChildPublishedResults;
using EducationPortal.Application.Parents.Queries.GetMyChildTimetable;
using EducationPortal.Application.Parents.Queries.GetMyChildFeeInvoicePdf;
using EducationPortal.Application.Parents.Queries.GetMyChildFees;
using EducationPortal.Application.Parents.Queries.GetMyChildHomework;
using EducationPortal.Application.Parents.Queries.GetMyChildren;
using EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceSummary;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomework;
using EducationPortal.Application.Timetable.Common;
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
    GetMyChildHomeworkQueryHandler getMyChildHomework,
    GetMyChildFeesQueryHandler getMyChildFees,
    GetMyChildFeeInvoicePdfQueryHandler getMyChildFeeInvoicePdf,
    GetMyChildPublishedResultsQueryHandler getMyChildPublishedResults,
    GetMyChildTimetableQueryHandler getMyChildTimetable) : ApiControllerBase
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

    [HttpGet("me/children/{studentId:guid}/fees")]
    [EndpointSummary("My child's fee invoices and receipts")]
    [EndpointDescription("Returns one linked child's fee invoices (not voided) and counter receipts. Refused with 403 unless the parent is linked to the child with financial notices on. Read only. Needs the Fees module and the View right.")]
    public async Task<ActionResult<MyChildFeesDto>> GetMyChildFees(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildFeesQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildFees.Handle(query, cancellationToken));
    }

    [HttpGet("me/fee-invoices/{id:guid}/pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Download my child's fee invoice as PDF")]
    [EndpointDescription("Returns a fee invoice as PDF when the parent is linked to the invoice's student with financial notices on. Read only. Needs the Fees module and the View right.")]
    public async Task<IActionResult> GetMyChildFeeInvoicePdf(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetMyChildFeeInvoicePdfQuery { InvoiceId = id };
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getMyChildFeeInvoicePdf.Handle(query, cancellationToken);
        return File(content, "application/pdf", fileName);
    }

    [HttpGet("me/children/{studentId:guid}/results")]
    [EndpointSummary("My child's published results")]
    [EndpointDescription("Returns one linked child's approved marks in published exam terms (report cards), per term. Drafts are never shown. Refused with 403 unless the parent is linked to the child with academic notices on. Read only. Needs the Exams module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyTermResultDto>>> GetMyChildResults(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildPublishedResultsQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildPublishedResults.Handle(query, cancellationToken));
    }

    [HttpGet("me/children/{studentId:guid}/timetable")]
    [EndpointSummary("My child's timetable for a day")]
    [EndpointDescription("Returns one linked child's lessons for one day (default today, UTC), for the classes the child is enrolled in. Refused with 403 unless the parent is linked to the child with academic notices on. Read only. Needs the Timetable module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<TimetableSlotDto>>> GetMyChildTimetable(Guid studentId, DateOnly? date, CancellationToken cancellationToken)
    {
        var query = new GetMyChildTimetableQuery { StudentId = studentId, Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildTimetable.Handle(query, cancellationToken));
    }
}
