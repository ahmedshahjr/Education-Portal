using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.SetLeaveAllowance;

/// <summary>
/// Sets how many days of one leave type a staff member may take in a year (EDP-63). Creates the allowance or changes it.
/// Needs the Edit right on HR and payroll and the campus the staff member is recorded on.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Edit)]
public record SetLeaveAllowanceCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The staff member's public id.</summary>
    public Guid StaffId { get; init; }

    /// <summary>The campus the staff member is recorded on. Campus access is checked on it.</summary>
    public Guid CampusId { get; init; }

    public LeaveType Type { get; init; }

    public int Year { get; init; }

    public int Days { get; init; }
}

public class SetLeaveAllowanceCommandValidator : AbstractValidator<SetLeaveAllowanceCommand>
{
    public SetLeaveAllowanceCommandValidator()
    {
        RuleFor(c => c.StaffId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.Year).InclusiveBetween(LeaveAllowance.MinYear, LeaveAllowance.MaxYear);
        RuleFor(c => c.Days).InclusiveBetween(0, LeaveAllowance.MaxDays);
    }
}

public class SetLeaveAllowanceCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public SetLeaveAllowanceCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(SetLeaveAllowanceCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Edit, cancellationToken);
        var staffId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StaffId, cancellationToken);

        var allowance = await _context.LeaveAllowances.FirstOrDefaultAsync(
            a => a.UserDetailsId == staffId && a.Type == request.Type && a.Year == request.Year,
            cancellationToken);

        if (allowance is null)
        {
            allowance = LeaveAllowance.Grant(schoolId, staffId, request.Type, request.Year, request.Days);
            _context.LeaveAllowances.Add(allowance);
        }
        else
        {
            allowance.Change(request.Days);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return allowance.PublicId;
    }
}
