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

namespace EducationPortal.Application.HrPayroll.Commands.RecordStaffAttendance;

/// <summary>
/// Records a staff member's attendance for one day (EDP-56). One row per person and day in the school: recording the same
/// day again corrects the status. A new mark needs the Create right on HR and payroll for the campus; a correction needs the
/// Edit right for the campus of the recorded mark. Future dates are refused.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll)]
public record RecordStaffAttendanceCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The staff member's public id.</summary>
    public Guid StaffId { get; init; }

    /// <summary>The campus that holds the record. Campus access is checked on it.</summary>
    public Guid CampusId { get; init; }

    public DateOnly Date { get; init; }

    public StaffAttendanceStatus Status { get; init; }

    public string? Remarks { get; init; }
}

public class RecordStaffAttendanceCommandValidator : AbstractValidator<RecordStaffAttendanceCommand>
{
    public RecordStaffAttendanceCommandValidator()
    {
        RuleFor(c => c.StaffId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Status).IsInEnum();
        RuleFor(c => c.Remarks).MaximumLength(StaffAttendance.RemarksMaxLength);
    }
}

public class RecordStaffAttendanceCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public RecordStaffAttendanceCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<Guid> Handle(RecordStaffAttendanceCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        var staffId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StaffId, cancellationToken);
        var today = await SchoolDate.TodayAsync(_context, _clock, schoolId, cancellationToken);

        var existing = await _context.StaffAttendances
            .FirstOrDefaultAsync(a => a.UserDetailsId == staffId && a.Date == request.Date, cancellationToken);
        if (existing is not null)
        {
            // A mark belongs to the campus it was recorded on; another campus never edits it (EDP-56).
            if (existing.CampusId != campusId)
            {
                await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);
                throw CalendarRules.Invalid(nameof(request.CampusId), ValidationMessages.AttendanceOtherCampus);
            }

            await _campusAccess.EnsureCampusAsync(existing.CampusId, ModuleCode.HrPayroll, AccessRight.Edit, cancellationToken);
            await DataLockRules.EnsureOpenAsync(_context, _clock, existing.CampusId, DataLockSection.HrStaffAttendanceAndLeaves, request.Date, cancellationToken);
            if (existing.Status != request.Status && string.IsNullOrWhiteSpace(request.Remarks))
            {
                throw CalendarRules.Invalid(nameof(request.Remarks), ValidationMessages.AttendanceCorrectionNeedsRemarks);
            }

            existing.ChangeStatus(request.Status, request.Remarks);
            await _context.SaveChangesAsync(cancellationToken);
            return existing.PublicId;
        }

        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, campusId, DataLockSection.HrStaffAttendanceAndLeaves, request.Date, cancellationToken);
        if (request.Date > today)
        {
            throw CalendarRules.Invalid(nameof(request.Date), ValidationMessages.AttendanceFutureDate);
        }

        var attendance = StaffAttendance.Record(schoolId, campusId, staffId, request.Date, request.Status, today, request.Remarks);
        _context.StaffAttendances.Add(attendance);
        await _context.SaveChangesAsync(cancellationToken);
        return attendance.PublicId;
    }
}
