using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetLeaveBalance;

/// <summary>One leave type's balance for a staff member in a year (EDP-63). Allowance and balance are null when HR has set no allowance.</summary>
public record LeaveBalanceDto(LeaveType Type, int? Allowance, int Used, int? Remaining);

/// <summary>
/// The leave balance of a staff member for each leave type in a year (EDP-63): the allowance minus the approved leave days
/// that start in that year. Needs the View right on HR and payroll and the campus the staff member is recorded on.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetLeaveBalanceQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The staff member's public id.</summary>
    public Guid StaffId { get; init; }

    /// <summary>The campus the staff member is recorded on. Campus access is checked on it.</summary>
    public Guid CampusId { get; init; }

    public int Year { get; init; }
}

public class GetLeaveBalanceQueryValidator : AbstractValidator<GetLeaveBalanceQuery>
{
    public GetLeaveBalanceQueryValidator()
    {
        RuleFor(q => q.StaffId).NotEmpty();
        RuleFor(q => q.CampusId).NotEmpty();
        RuleFor(q => q.Year).InclusiveBetween(LeaveAllowance.MinYear, LeaveAllowance.MaxYear);
    }
}

public class GetLeaveBalanceQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetLeaveBalanceQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<LeaveBalanceDto>> Handle(GetLeaveBalanceQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);
        var staffId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StaffId, cancellationToken);

        return await LeaveBalanceReader.ReadAsync(_context, staffId, request.Year, cancellationToken);
    }
}
