using EducationPortal.Application.Attendance.Commands.SaveDailyRegister;
using EducationPortal.Application.Attendance.Commands.SetRegisterLock;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Attendance.Queries.GetAttendanceCorrections;
using EducationPortal.Application.Attendance.Queries.GetAttendanceLockHistory;
using EducationPortal.Application.Attendance.Queries.GetAttendanceRegisters;
using EducationPortal.Application.Attendance.Queries.GetDailyRegister;
using EducationPortal.Application.Attendance.Queries.GetUnmarkedSections;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The daily attendance register of each section (EDP-33).</summary>
[Route("api/AttendanceRegisters")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class AttendanceRegistersController(
    IRequestRules rules,
    GetDailyRegisterQueryHandler getDailyRegister,
    GetAttendanceRegistersQueryHandler getRegisters,
    SaveDailyRegisterCommandHandler saveDailyRegister,
    GetAttendanceCorrectionsQueryHandler getCorrections,
    GetAttendanceLockHistoryQueryHandler getLockHistory,
    SetAttendanceRegisterLockCommandHandler setLock,
    GetUnmarkedSectionsQueryHandler getUnmarkedSections) : ApiControllerBase
{
    [HttpGet("daily")]
    [EndpointSummary("Open the daily register")]
    [EndpointDescription("Returns the roll of a section for a day, with each student's status (Present when not yet saved) and the counts. Only a teacher assigned to the section or an administrator. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<DailyRegisterDto>> GetDailyRegister(Guid sectionId, DateOnly date, CancellationToken cancellationToken)
    {
        var query = new GetDailyRegisterQuery { SectionId = sectionId, Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getDailyRegister.Handle(query, cancellationToken));
    }

    [HttpPut("daily")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Save the daily register")]
    [EndpointDescription("Saves the statuses of the whole active roll of a section for a day, creating or updating the register. Refused for a future date or a closed period. Needs the Attendance module and the Create right (Edit to change a saved register).")]
    public async Task<ActionResult<Guid>> SaveDailyRegister(SaveDailyRegisterCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await saveDailyRegister.Handle(command, cancellationToken));
    }

    [HttpGet]
    [EndpointSummary("List the saved registers")]
    [EndpointDescription("Lists the saved registers, newest first, with the counts and the attendance percentage. Optionally for one section, a date range and the lock state. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<AttendanceRegisterSummaryDto>>> GetAttendanceRegisters(Guid? sectionId, DateOnly? from, DateOnly? to, bool? locked, CancellationToken cancellationToken)
    {
        var query = new GetAttendanceRegistersQuery { SectionId = sectionId, From = from, To = to, Locked = locked };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRegisters.Handle(query, cancellationToken));
    }

    [HttpGet("unmarked")]
    [EndpointSummary("List the sections not yet marked on a day")]
    [EndpointDescription("Lists the sections of the user's campuses (and, for a teacher, their own sections) with no saved register on the day. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<UnmarkedSectionDto>>> GetUnmarkedSections(DateOnly date, CancellationToken cancellationToken)
    {
        var query = new GetUnmarkedSectionsQuery { Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getUnmarkedSections.Handle(query, cancellationToken));
    }

    [HttpPut("lock")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Lock or unlock a register")]
    [EndpointDescription("Locks a saved register so no teacher can change it, or unlocks it. Needs the Attendance module and the Approve right on the register's campus (EDP-34).")]
    public async Task<IActionResult> SetRegisterLock(SetAttendanceRegisterLockCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await setLock.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("corrections")]
    [EndpointSummary("List the correction audit log")]
    [EndpointDescription("Lists every change of a saved mark with its old and new status, the reason and who changed it, newest first. Optionally for one section, one student and a range of register dates (EDP-34). Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<AttendanceCorrectionDto>>> GetCorrections(Guid? campusId, Guid? sectionId, Guid? studentId, Guid? changedById, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var query = new GetAttendanceCorrectionsQuery { CampusId = campusId, SectionId = sectionId, StudentId = studentId, ChangedById = changedById, From = from, To = to };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getCorrections.Handle(query, cancellationToken));
    }

    [HttpGet("lock-history")]
    [EndpointSummary("List the lock history")]
    [EndpointDescription("Lists every lock and unlock of a saved register, newest first, with the campus, section, register date, who changed it and, for an unlock, the reason (EDP-34). Optionally for one section. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<AttendanceLockChangeDto>>> GetLockHistory(Guid? sectionId, CancellationToken cancellationToken)
    {
        var query = new GetAttendanceLockHistoryQuery { SectionId = sectionId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getLockHistory.Handle(query, cancellationToken));
    }
}
