using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.TeacherPortal.Common;
using EducationPortal.Application.TeacherPortal.Queries.GetMyCampuses;
using EducationPortal.Application.TeacherPortal.Queries.GetMyDailyRegisters;
using EducationPortal.Application.TeacherPortal.Queries.GetMyMarkSheets;
using EducationPortal.Application.TeacherPortal.Queries.GetMyPayslipPdf;
using EducationPortal.Application.TeacherPortal.Queries.GetMyPayslips;
using EducationPortal.Application.TeacherPortal.Queries.GetMyTeachingDay;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The teacher's own daily workspace (EDP-18). Every read is derived from the signed-in account, never from the client.</summary>
[Route("api/TeacherPortal")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class TeacherPortalController(
    IRequestRules rules,
    GetMyTeachingDayQueryHandler getMyTeachingDay,
    GetMyMarkSheetsQueryHandler getMyMarkSheets,
    GetMyDailyRegistersQueryHandler getMyDailyRegisters,
    GetMyPayslipsQueryHandler getMyPayslips,
    GetMyPayslipPdfQueryHandler getMyPayslipPdf,
    IPayslipRenderer payslipRenderer,
    GetMyCampusesQueryHandler getMyCampuses) : ApiControllerBase
{
    [HttpGet("my-day")]
    [EndpointSummary("My teaching day")]
    [EndpointDescription("Returns the signed-in teacher's lessons for one day, defaulting to today: the teacher's own courses, plus the lessons they cover that day as a substitute (flagged). Needs the Timetable module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<TeachingDayLessonDto>>> GetMyTeachingDay(DateOnly? date, CancellationToken cancellationToken)
    {
        var query = new GetMyTeachingDayQuery { Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyTeachingDay.Handle(query, cancellationToken));
    }

    [HttpGet("my-campuses")]
    [EndpointSummary("My campuses")]
    [EndpointDescription("Returns the campuses the signed-in person is assigned to, with their names, for the campus filter on My Teaching Day. Needs the Timetable module only.")]
    public async Task<ActionResult<IReadOnlyList<MyCampusDto>>> GetMyCampuses(CancellationToken cancellationToken)
    {
        var query = new GetMyCampusesQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyCampuses.Handle(query, cancellationToken));
    }

    [HttpGet("my-mark-sheets")]
    [EndpointSummary("My mark sheets")]
    [EndpointDescription("Returns the mark sheets of the courses the signed-in teacher teaches, with their status and the principal's return remarks, optionally for one exam term. Needs the Exams module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MarkSheetSummaryDto>>> GetMyMarkSheets(Guid? examTermId, CancellationToken cancellationToken)
    {
        var query = new GetMyMarkSheetsQuery { ExamTermId = examTermId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyMarkSheets.Handle(query, cancellationToken));
    }

    [HttpGet("my-registers")]
    [EndpointSummary("My attendance registers for a day")]
    [EndpointDescription("Returns, for each course the signed-in teacher teaches, whether its attendance register is saved and locked for the day (defaulting to today). Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyDailyRegisterDto>>> GetMyDailyRegisters(DateOnly? date, CancellationToken cancellationToken)
    {
        var query = new GetMyDailyRegistersQuery { Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyDailyRegisters.Handle(query, cancellationToken));
    }

    [HttpGet("my-payslips")]
    [EndpointSummary("My payslips")]
    [EndpointDescription("Returns the signed-in staff member's own payslips from approved payroll runs, newest first. Only the account's own line is read. Needs the HR & Payroll module; no right is needed to read one's own payslips.")]
    public async Task<ActionResult<IReadOnlyList<MyPayslipDto>>> GetMyPayslips(CancellationToken cancellationToken)
    {
        var query = new GetMyPayslipsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyPayslips.Handle(query, cancellationToken));
    }

    [HttpGet("my-payslips/{id:guid}/pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Download my payslip")]
    [EndpointDescription("The PDF payslip of the signed-in staff member for one approved payroll run. Any other staff member's line, a draft run or an unknown run returns 404. Needs the HR & Payroll module; no right is needed.")]
    public async Task<IActionResult> GetMyPayslipPdf(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetMyPayslipPdfQuery { RunId = id };
        await rules.CheckAsync(query, cancellationToken);
        var payslip = await getMyPayslipPdf.Handle(query, cancellationToken);
        return File(payslipRenderer.Render(payslip), "application/pdf", "payslip.pdf");
    }
}
