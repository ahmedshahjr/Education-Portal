using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Web.Filters;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Parents.Commands.ApplyStudentLeave;
using EducationPortal.Application.Parents.Commands.CancelStudentLeave;
using EducationPortal.Application.Parents.Queries.GetMyNotices;
using EducationPortal.Application.Parents.Queries.GetMyChildAttendance;
using EducationPortal.Application.Parents.Queries.GetMyChildLeaveRequests;
using EducationPortal.Application.Parents.Queries.GetMyChildPublishedResults;
using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;
using EducationPortal.Application.Parents.Queries.GetMyChildTimetable;
using EducationPortal.Application.Parents.Queries.GetMyChildTransport;
using EducationPortal.Application.Parents.Queries.GetMyChildHostel;
using EducationPortal.Application.Parents.Queries.GetMyChildFeeInvoice;
using EducationPortal.Application.Parents.Queries.GetMyChildFeeInvoicePdf;
using EducationPortal.Application.Parents.Queries.GetMyChildFeeReceipt;
using EducationPortal.Application.Parents.Queries.GetMyChildFeeReceiptPdf;
using EducationPortal.Application.Parents.Queries.GetMyChildFees;
using EducationPortal.Application.Parents.Queries.GetMyChildHomework;
using EducationPortal.Application.Parents.Queries.GetMyChildHomeworkFile;
using EducationPortal.Application.Parents.Queries.GetMyChildHomeworkFiles;
using EducationPortal.Application.Parents.Queries.GetMyChildHomeworkWorksheet;
using EducationPortal.Application.Parents.Queries.GetMyChildren;
using EducationPortal.Application.Parents.Queries.GetMyChildSummaries;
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
    GetMyChildSummariesQueryHandler getMyChildSummaries,
    GetMyChildAttendanceQueryHandler getMyChildAttendance,
    GetMyChildHomeworkQueryHandler getMyChildHomework,
    GetMyChildHomeworkFilesQueryHandler getMyChildHomeworkFiles,
    GetMyChildHomeworkFileQueryHandler getMyChildHomeworkFile,
    GetMyChildHomeworkWorksheetQueryHandler getMyChildHomeworkWorksheet,
    GetMyChildFeesQueryHandler getMyChildFees,
    GetMyChildFeeInvoicePdfQueryHandler getMyChildFeeInvoicePdf,
    GetMyChildFeeInvoiceQueryHandler getMyChildFeeInvoice,
    GetMyChildFeeReceiptQueryHandler getMyChildFeeReceipt,
    GetMyChildFeeReceiptPdfQueryHandler getMyChildFeeReceiptPdf,
    GetMyChildPublishedResultsQueryHandler getMyChildPublishedResults,
    GetMyChildResultPdfQueryHandler getMyChildResultPdf,
    GetMyChildTimetableQueryHandler getMyChildTimetable,
    GetMyChildTransportQueryHandler getMyChildTransport,
    GetMyChildHostelQueryHandler getMyChildHostel,
    ApplyStudentLeaveCommandHandler applyStudentLeave,
    CancelStudentLeaveCommandHandler cancelStudentLeave,
    GetMyChildLeaveRequestsQueryHandler getMyChildLeaveRequests,
    GetMyNoticesQueryHandler getMyNotices) : ApiControllerBase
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

    [HttpGet("me/child-summaries")]
    [EndpointSummary("My children's household header")]
    [EndpointDescription("Returns each linked child with the class level of the active enrolment and the first campus. Read only. Needs the Students module.")]
    public async Task<ActionResult<IReadOnlyList<MyChildSummaryDto>>> GetMyChildSummaries(CancellationToken cancellationToken)
    {
        var query = new GetMyChildSummariesQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildSummaries.Handle(query, cancellationToken));
    }

    [HttpGet("me/children/{studentId:guid}/attendance")]
    [EndpointSummary("My child's attendance per course")]
    [EndpointDescription("Returns one linked child's attendance counts per course. Refused with 403 unless the parent is linked to the child with academic notices on. Read only. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MySectionAttendanceDto>>> GetMyChildAttendance(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildAttendanceQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildAttendance.Handle(query, cancellationToken));
    }

    [HttpGet("me/children/{studentId:guid}/homework")]
    [EndpointSummary("My child's homework")]
    [EndpointDescription("Returns the homework of one linked child's classes, soonest due first. Refused with 403 unless the parent is linked to the child with academic notices on. Read only. Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<ChildHomeworkDto>>> GetMyChildHomework(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildHomeworkQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildHomework.Handle(query, cancellationToken));
    }

    [HttpGet("me/children/{studentId:guid}/homework/{assignmentId:guid}/files")]
    [EndpointSummary("My child's homework files")]
    [EndpointDescription("Lists the files one linked child uploaded for one homework, oldest first. Refused with 403 unless the parent is linked to the child with academic notices on and the child is in the class. Read only. Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HomeworkFileInfoDto>>> GetMyChildHomeworkFiles(Guid studentId, Guid assignmentId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildHomeworkFilesQuery { StudentId = studentId, AssignmentId = assignmentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildHomeworkFiles.Handle(query, cancellationToken));
    }

    [HttpGet("me/children/{studentId:guid}/homework/{assignmentId:guid}/files/{fileId:guid}")]
    [Produces("application/octet-stream")]
    [EndpointSummary("Download one of my child's homework files")]
    [EndpointDescription("Returns one homework file of a linked child as an attachment. Refused with 403 unless the parent is linked to the child with academic notices on and the child is in the class; another child's file is not found. Read only. Needs the LMS module and the View right.")]
    public async Task<IActionResult> GetMyChildHomeworkFile(Guid studentId, Guid assignmentId, Guid fileId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildHomeworkFileQuery { StudentId = studentId, AssignmentId = assignmentId, FileId = fileId };
        await rules.CheckAsync(query, cancellationToken);
        var file = await getMyChildHomeworkFile.Handle(query, cancellationToken);
        // Always an attachment, never inline, with nosniff: a browser must not render a student's file as a page (SEC-WEB).
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "no-store";
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("me/children/{studentId:guid}/homework/{assignmentId:guid}/worksheets/{worksheetId:guid}")]
    [Produces("application/octet-stream")]
    [EndpointSummary("Download a worksheet of my child's homework")]
    [EndpointDescription("Returns one worksheet a teacher attached to a linked child's homework, as an attachment. Refused with 403 unless the parent is linked to the child with academic notices on and the child is in the class. Read only. Needs the LMS module and the View right.")]
    public async Task<IActionResult> GetMyChildHomeworkWorksheet(Guid studentId, Guid assignmentId, Guid worksheetId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildHomeworkWorksheetQuery { StudentId = studentId, AssignmentId = assignmentId, WorksheetId = worksheetId };
        await rules.CheckAsync(query, cancellationToken);
        var file = await getMyChildHomeworkWorksheet.Handle(query, cancellationToken);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "no-store";
        return File(file.Content, file.ContentType, file.FileName);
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

    [HttpGet("me/children/{studentId:guid}/fees/invoices/{id:guid}")]
    [EndpointSummary("My child's fee invoice with lines and payments")]
    [EndpointDescription("Returns one invoice of a linked child with its line items and the payments made against it. Refused with 403 unless the parent is linked to the child with financial notices on; another child's invoice, or a voided one, is not found. Read only. Needs the Fees module and the View right.")]
    public async Task<ActionResult<MyChildFeeInvoiceDto>> GetMyChildFeeInvoice(Guid studentId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetMyChildFeeInvoiceQuery { StudentId = studentId, InvoiceId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildFeeInvoice.Handle(query, cancellationToken));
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

    [HttpGet("me/children/{studentId:guid}/fees/receipts/{id:guid}")]
    [EndpointSummary("My child's fee receipt")]
    [EndpointDescription("Returns one counter receipt of a linked child. Refused with 403 unless the parent is linked to the child with financial notices on; a receipt of another child, or of a voided invoice, is not found. Read only. Needs the Fees module and the View right.")]
    public async Task<ActionResult<FeeReceiptDto>> GetMyChildFeeReceipt(Guid studentId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetMyChildFeeReceiptQuery { StudentId = studentId, ReceiptId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildFeeReceipt.Handle(query, cancellationToken));
    }

    [HttpGet("me/fee-receipts/{id:guid}/pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Download my child's fee receipt as PDF")]
    [EndpointDescription("Returns a counter receipt as PDF when the parent is linked to the receipt's student with financial notices on. Read only. Needs the Fees module and the View right.")]
    public async Task<IActionResult> GetMyChildFeeReceiptPdf(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetMyChildFeeReceiptPdfQuery { ReceiptId = id };
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getMyChildFeeReceiptPdf.Handle(query, cancellationToken);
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

    [HttpGet("me/children/{studentId:guid}/results/{examTermId:guid}/pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("My child's published result as PDF")]
    [EndpointDescription("Returns one published exam term of a linked child as a report card PDF. Refused with 403 unless the parent is linked to the child with academic notices on; a term that is not published for the child is not found. Read only. Needs the Exams module and the View right.")]
    public async Task<IActionResult> GetMyChildResultPdf(Guid studentId, Guid examTermId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildResultPdfQuery { StudentId = studentId, ExamTermId = examTermId };
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getMyChildResultPdf.Handle(query, cancellationToken);
        return File(content, "application/pdf", fileName);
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

    [HttpGet("me/children/{studentId:guid}/leave-requests")]
    [EndpointSummary("My child's leave requests")]
    [EndpointDescription("Returns the leave requests sent for one linked child, newest first. Refused with 403 unless the parent is linked to the child. Read only. Needs the Parent communication module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyChildLeaveRequestDto>>> GetMyChildLeaveRequests(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildLeaveRequestsQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildLeaveRequests.Handle(query, cancellationToken));
    }

    [HttpGet("me/notices")]
    [EndpointSummary("My school notices")]
    [EndpointDescription("Returns the school notices (broadcasts) sent to the signed-in parent, newest first, up to 100. Read only. Needs the Parent communication module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyNoticeDto>>> GetMyNotices(CancellationToken cancellationToken)
    {
        var query = new GetMyNoticesQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyNotices.Handle(query, cancellationToken));
    }

    [HttpPost("me/leave-requests")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Send a leave request for my child")]
    [EndpointDescription("A linked parent sends a leave request for one child: the child's public id, the first and last day, and the reason. The request starts pending and gets the request's id. Refused with 403 unless the parent is linked to the child. Needs the Parent communication module and the Create right.")]
    public async Task<ActionResult<Guid>> ApplyStudentLeave(ApplyStudentLeaveCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await applyStudentLeave.Handle(command, cancellationToken));
    }

    [HttpPost("me/leave-requests/{id:guid}/cancel")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Cancel my leave request")]
    [EndpointDescription("The parent who sent a leave request withdraws it while it is pending. A decided request is refused. Another parent's request is refused with 403. Needs the Parent communication module and the Create right.")]
    public async Task<IActionResult> CancelStudentLeave(Guid id, CancellationToken cancellationToken)
    {
        var command = new CancelStudentLeaveCommand { LeaveRequestId = id };
        await rules.CheckAsync(command, cancellationToken);
        await cancelStudentLeave.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("me/children/{studentId:guid}/hostel")]
    [EndpointSummary("A child's hostel room and out-passes")]
    [EndpointDescription("Returns the linked child's current room and latest out-passes. Another child is refused. Needs the Hostel module.")]
    public async Task<ActionResult<MyChildHostelDto>> GetMyChildHostel(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildHostelQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildHostel.Handle(query, cancellationToken));
    }

    [HttpGet("me/children/{studentId:guid}/transport")]
    [EndpointSummary("A child's school transport")]
    [EndpointDescription("Returns the linked child's route, stop, pickup time and vehicle, or nothing when the child has no seat. Another child is refused. Needs the Transport module.")]
    public async Task<ActionResult<IReadOnlyList<MyChildTransportDto>>> GetMyChildTransport(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetMyChildTransportQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyChildTransport.Handle(query, cancellationToken));
    }
}
