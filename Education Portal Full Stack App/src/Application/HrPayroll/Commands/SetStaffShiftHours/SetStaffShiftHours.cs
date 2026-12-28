using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.SetStaffShiftHours;

/// <summary>
/// Sets the hours of one shift on a campus (EDP-56). The school enters them; there are no defaults. Setting a shift that
/// already has hours changes them. Needs the Edit right on HR and payroll and the campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Edit)]
public record SetStaffShiftHoursCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus whose shift this is.</summary>
    public Guid CampusId { get; init; }

    public ShiftRoster Shift { get; init; }

    public TimeOnly StartTime { get; init; }

    /// <summary>An end before the start is an overnight shift.</summary>
    public TimeOnly EndTime { get; init; }
}

public class SetStaffShiftHoursCommandValidator : AbstractValidator<SetStaffShiftHoursCommand>
{
    public SetStaffShiftHoursCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Shift).IsInEnum();
        RuleFor(c => c.EndTime).NotEqual(c => c.StartTime);
    }
}

public class SetStaffShiftHoursCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public SetStaffShiftHoursCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task Handle(SetStaffShiftHoursCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Edit, cancellationToken);

        var existing = await _context.StaffShiftHours
            .FirstOrDefaultAsync(h => h.CampusId == campusId && h.Shift == request.Shift, cancellationToken);
        if (existing is not null)
        {
            existing.Change(request.StartTime, request.EndTime);
        }
        else
        {
            _context.StaffShiftHours.Add(StaffShiftHours.Set(schoolId, campusId, request.Shift, request.StartTime, request.EndTime));
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
