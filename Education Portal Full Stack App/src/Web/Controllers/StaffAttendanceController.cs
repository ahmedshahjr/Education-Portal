using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffAttendance;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffTimes;
using EducationPortal.Application.HrPayroll.Commands.SaveStaffRegister;
using EducationPortal.Application.HrPayroll.Commands.SetStaffShiftHours;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetMyStaffAttendance;
using EducationPortal.Application.HrPayroll.Queries.GetStaffAttendance;
using EducationPortal.Application.HrPayroll.Queries.GetStaffRoster;
using EducationPortal.Application.HrPayroll.Queries.GetStaffShiftHours;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

[Route("api/StaffAttendance")]
public class StaffAttendanceController(
    IRequestRules rules,
    GetStaffAttendanceQueryHandler getAttendance,
    GetMyStaffAttendanceQueryHandler getMyAttendance,
    RecordStaffAttendanceCommandHandler recordAttendance,
    RecordStaffTimesCommandHandler recordTimes,
    GetStaffShiftHoursQueryHandler getShiftHours,
    SetStaffShiftHoursCommandHandler setShiftHours,
    GetStaffRosterQueryHandler getRoster,
    SaveStaffRegisterCommandHandler saveRegister) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the staff attendance register of a campus")]
    [EndpointDescription("Returns each day's attendance for a date range of at most 62 days, newest first. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<StaffAttendanceDto>>> GetRegister(Guid? schoolId, Guid? campusId, DateTime from, DateTime to, StaffTrack? track, NonTeachingDepartment? department, CancellationToken cancellationToken)
    {
        // The generated client sends ISO date-times (for example 2026-12-26T00:00:00.000Z), which DateOnly does not bind,
        // so the day is taken from the date-time instead (EDP-56), the same as GetMyStaffAttendance.
        var query = new GetStaffAttendanceQuery { SchoolId = schoolId, CampusId = campusId, From = DateOnly.FromDateTime(from), To = DateOnly.FromDateTime(to), Track = track, Department = department };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getAttendance.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Record a staff member's attendance for a day")]
    [EndpointDescription("Records the status for one person and day. A new mark needs the Create right on HR and payroll; correcting a recorded mark needs the Edit right for its campus.")]
    public async Task<ActionResult<Guid>> RecordAttendance(Guid? schoolId, RecordStaffAttendanceCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await recordAttendance.Handle(request, cancellationToken));
    }

    [HttpGet("roster")]
    [EndpointSummary("List the staff of a campus still to be marked for a day")]
    [EndpointDescription("Returns the campus staff with no attendance mark for the day, with their shift. Needs the View right on HR and payroll.")]
    public async Task<ActionResult<IReadOnlyList<StaffRosterEntryDto>>> GetUnmarkedStaff(Guid? schoolId, Guid campusId, DateTime date, CancellationToken cancellationToken)
    {
        var query = new GetStaffRosterQuery { SchoolId = schoolId, CampusId = campusId, Date = DateOnly.FromDateTime(date) };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRoster.Handle(query, cancellationToken));
    }

    [HttpPost("register")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Save a campus's staff register for a day")]
    [EndpointDescription("Adds the marks of the listed staff in one save; people already marked keep their mark. Needs the Create right on HR and payroll.")]
    public async Task<IActionResult> SaveDayRegister(Guid? schoolId, SaveStaffRegisterCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        await saveRegister.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("my")]
    [EndpointSummary("Read my own attendance days")]
    [EndpointDescription("Returns the signed-in person's own staff attendance days in a range of at most 62 days, newest first. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<MyStaffAttendanceDayDto>>> GetMyStaffAttendance(DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        // The generated client sends ISO date-times (for example 2026-12-24T00:00:00.000Z), which DateOnly does not bind,
        // so the day is taken from the date-time instead.
        var query = new GetMyStaffAttendanceQuery { From = DateOnly.FromDateTime(from), To = DateOnly.FromDateTime(to) };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyAttendance.Handle(query, cancellationToken));
    }

    [HttpPost("times")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Record a staff member's check-in and check-out times for a day")]
    [EndpointDescription("Records the check-in and check-out times of one person and day. A day with no attendance is recorded as Present. Needs the Create right on HR and payroll.")]
    public async Task<IActionResult> RecordTimes(Guid? schoolId, RecordStaffTimesCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        await recordTimes.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("shift-hours")]
    [EndpointSummary("List the shift hours of a campus")]
    [EndpointDescription("Returns the hours the school entered for each shift on the campus. Needs the View right on HR and payroll.")]
    public async Task<ActionResult<IReadOnlyList<StaffShiftHoursDto>>> GetShiftHours(Guid? schoolId, Guid campusId, CancellationToken cancellationToken)
    {
        var query = new GetStaffShiftHoursQuery { SchoolId = schoolId, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getShiftHours.Handle(query, cancellationToken));
    }

    [HttpPut("shift-hours")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Set the hours of a shift on a campus")]
    [EndpointDescription("Sets the start and end of one shift on the campus, changing them when already set. Needs the Edit right on HR and payroll.")]
    public async Task<IActionResult> SetShiftHours(Guid? schoolId, SetStaffShiftHoursCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        await setShiftHours.Handle(request, cancellationToken);
        return NoContent();
    }
}
