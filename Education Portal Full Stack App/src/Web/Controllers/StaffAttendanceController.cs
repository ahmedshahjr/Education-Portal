using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffAttendance;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetStaffAttendance;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

[Route("api/StaffAttendance")]
public class StaffAttendanceController(
    IRequestRules rules,
    GetStaffAttendanceQueryHandler getAttendance,
    RecordStaffAttendanceCommandHandler recordAttendance) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the staff attendance register of a campus")]
    [EndpointDescription("Returns each day's attendance for a date range of at most 62 days, newest first. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<StaffAttendanceDto>>> GetRegister(Guid? schoolId, Guid? campusId, DateOnly from, DateOnly to, StaffTrack? track, NonTeachingDepartment? department, CancellationToken cancellationToken)
    {
        var query = new GetStaffAttendanceQuery { SchoolId = schoolId, CampusId = campusId, From = from, To = to, Track = track, Department = department };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getAttendance.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Record a staff member's attendance for a day")]
    [EndpointDescription("Records the status for one person and day, or corrects it when the day is already recorded. Needs the Create right on HR and payroll.")]
    public async Task<ActionResult<Guid>> RecordAttendance(Guid? schoolId, RecordStaffAttendanceCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await recordAttendance.Handle(request, cancellationToken));
    }
}
