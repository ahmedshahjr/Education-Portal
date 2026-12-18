using EducationPortal.Application.Attendance.Commands.SaveDailyRegister;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Attendance.Queries.GetAttendanceRegisters;
using EducationPortal.Application.Attendance.Queries.GetDailyRegister;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The daily attendance register of each course (EDP-33).</summary>
[Route("api/AttendanceRegisters")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class AttendanceRegistersController(
    IRequestRules rules,
    GetDailyRegisterQueryHandler getDailyRegister,
    GetAttendanceRegistersQueryHandler getRegisters,
    SaveDailyRegisterCommandHandler saveDailyRegister) : ApiControllerBase
{
    [HttpGet("daily")]
    [EndpointSummary("Open the daily register")]
    [EndpointDescription("Returns the roll of a course for a day, with each student's status (Present when not yet saved) and the counts. Only the course's teacher or an administrator. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<DailyRegisterDto>> GetDailyRegister(Guid courseId, DateOnly date, CancellationToken cancellationToken)
    {
        var query = new GetDailyRegisterQuery { CourseId = courseId, Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getDailyRegister.Handle(query, cancellationToken));
    }

    [HttpPut("daily")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Save the daily register")]
    [EndpointDescription("Saves the statuses of the whole active roll of a course for a day, creating or updating the register. Refused for a future date or a closed period. Needs the Attendance module and the Create right (Edit to change a saved register).")]
    public async Task<ActionResult<Guid>> SaveDailyRegister(SaveDailyRegisterCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await saveDailyRegister.Handle(command, cancellationToken));
    }

    [HttpGet]
    [EndpointSummary("List the saved registers")]
    [EndpointDescription("Lists the saved registers, newest first, with the counts and the attendance percentage. Optionally for one course and a date range. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<AttendanceRegisterSummaryDto>>> GetAttendanceRegisters(Guid? courseId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var query = new GetAttendanceRegistersQuery { CourseId = courseId, From = from, To = to };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRegisters.Handle(query, cancellationToken));
    }
}
