using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Time;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.RecordStaffTimes;

/// <summary>
/// Records a staff member's check-in and check-out times for a day (EDP-56). The times are entered as the time on the
/// campus, so no time zone is applied here. A day with no attendance yet is recorded as Present. A new day needs
/// the Create right on HR and payroll for the campus; changing a recorded day needs the Edit right for its campus. Future
/// dates and closed periods are refused.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll)]
public record RecordStaffTimesCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid StaffId { get; init; }

    public Guid CampusId { get; init; }

    public DateOnly Date { get; init; }

    public TimeOnly? CheckInTime { get; init; }

    public TimeOnly? CheckOutTime { get; init; }
}

public class RecordStaffTimesCommandValidator : AbstractValidator<RecordStaffTimesCommand>
{
    public RecordStaffTimesCommandValidator()
    {
        RuleFor(c => c.StaffId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c).Must(c => c.CheckInTime is not null || c.CheckOutTime is not null)
            .WithMessage(_ => ValidationMessages.StaffCheckTimeRequired);
    }
}

public class RecordStaffTimesCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public RecordStaffTimesCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task Handle(RecordStaffTimesCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        var staffId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StaffId, cancellationToken);
        var today = await SchoolDate.TodayAsync(_context, _clock, schoolId, cancellationToken);
        var attendance = await _context.StaffAttendances
            .FirstOrDefaultAsync(a => a.UserDetailsId == staffId && a.Date == request.Date, cancellationToken);

        // A recorded day belongs to the campus it was recorded on; another campus never edits it.
        if (attendance is not null && attendance.CampusId != campusId)
        {
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);
            throw CalendarRules.Invalid(nameof(request.CampusId), ValidationMessages.AttendanceOtherCampus);
        }

        var right = attendance is null ? AccessRight.Create : AccessRight.Edit;
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, right, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, campusId, DataLockSection.HrStaffAttendanceAndLeaves, request.Date, cancellationToken);
        if (attendance is null && request.Date > today)
        {
            throw CalendarRules.Invalid(nameof(request.Date), ValidationMessages.AttendanceFutureDate);
        }

        // The day's times after this request: a value that is not sent keeps what is recorded.
        var newCheckIn = request.CheckInTime ?? attendance?.CheckInTime;
        var newCheckOut = request.CheckOutTime ?? attendance?.CheckOutTime;
        if (newCheckIn > newCheckOut)
        {
            throw CalendarRules.Invalid(nameof(request.CheckOutTime), ValidationMessages.AttendanceCheckOutBeforeCheckIn);
        }

        if (attendance is null)
        {
            attendance = StaffAttendance.Record(schoolId, campusId, staffId, request.Date, StaffAttendanceStatus.Present, today, null);
            _context.StaffAttendances.Add(attendance);
        }

        // A new pair that lies wholly after the recorded check-out is written check-out first, so no half of it is refused.
        var checkOutFirst = request.CheckOutTime is not null && request.CheckInTime > attendance.CheckOutTime;
        if (checkOutFirst)
        {
            attendance.RecordCheckOut(request.CheckOutTime!.Value);
        }

        if (request.CheckInTime is { } checkIn)
        {
            attendance.RecordCheckIn(checkIn);
            await MarkLateIfPastShiftStartAsync(attendance, checkIn, cancellationToken);
        }

        if (!checkOutFirst && request.CheckOutTime is { } checkOut)
        {
            attendance.RecordCheckOut(checkOut);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// A check-in after the start of the person's shift on the campus is late. Nothing is marked when the campus has no hours
    /// set for that shift, or the person has no shift on their staff profile (EDP-56).
    /// </summary>
    private async Task MarkLateIfPastShiftStartAsync(StaffAttendance attendance, TimeOnly checkIn, CancellationToken cancellationToken)
    {
        var shift = await _context.StaffProfiles
            .Where(p => p.CampusId == attendance.CampusId && p.UserDetailsId == attendance.UserDetailsId)
            .Select(p => p.ShiftRoster)
            .FirstOrDefaultAsync(cancellationToken);
        if (shift is not { } roster)
        {
            return;
        }

        var hours = await _context.StaffShiftHours
            .FirstOrDefaultAsync(h => h.CampusId == attendance.CampusId && h.Shift == roster, cancellationToken);
        if (hours is not null && hours.IsLate(checkIn))
        {
            attendance.MarkLateFromCheckIn();
        }
    }
}
