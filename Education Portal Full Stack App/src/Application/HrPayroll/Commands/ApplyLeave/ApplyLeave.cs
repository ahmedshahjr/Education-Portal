using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.ApplyLeave;

/// <summary>
/// Applies for leave for a staff member (EDP-57). The billable days follow the country's weekend days and the campus's
/// holidays, with the weekend sandwich rule. A new application may not overlap another one that is not rejected. Needs the
/// Create right on HR and payroll and the campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Create)]
public record ApplyLeaveCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The staff member's public id.</summary>
    public Guid StaffId { get; init; }

    /// <summary>The campus the leave is recorded on. Campus access is checked on it.</summary>
    public Guid CampusId { get; init; }

    public LeaveType Type { get; init; }

    public DateOnly StartDate { get; init; }

    public DateOnly EndDate { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class ApplyLeaveCommandValidator : AbstractValidator<ApplyLeaveCommand>
{
    public ApplyLeaveCommandValidator()
    {
        RuleFor(c => c.StaffId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.EndDate).GreaterThanOrEqualTo(c => c.StartDate);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(LeaveApplication.ReasonMaxLength);
    }
}

public class ApplyLeaveCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public ApplyLeaveCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider clock)
    {
        _clock = clock;
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(ApplyLeaveCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);
        var staffId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StaffId, cancellationToken);

        await DataLockRules.EnsureOpenRangeAsync(_context, _clock, campusId, DataLockSection.HrStaffAttendanceAndLeaves, request.StartDate, request.EndDate, cancellationToken);

        await LeaveRequestRules.EnsureNoOverlapAsync(_context, staffId, request.StartDate, request.EndDate, cancellationToken);
        var billableDays = await LeaveRequestRules.CountBillableDaysAsync(_context, schoolId, campusId, request.StartDate, request.EndDate, cancellationToken);

        var leave = LeaveApplication.Apply(schoolId, campusId, staffId, request.Type, request.StartDate, request.EndDate, billableDays, request.Reason);
        _context.LeaveApplications.Add(leave);
        await _context.SaveChangesAsync(cancellationToken);
        return leave.PublicId;
    }
}
