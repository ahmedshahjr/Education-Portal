using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetStaffShiftHours;

/// <summary>The hours of the shifts of one campus (EDP-56). Needs the View right on HR and payroll and the campus.</summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetStaffShiftHoursQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid CampusId { get; init; }
}

public class GetStaffShiftHoursQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetStaffShiftHoursQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<StaffShiftHoursDto>> Handle(GetStaffShiftHoursQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        return await _context.StaffShiftHours
            .AsNoTracking()
            .Where(h => h.CampusId == campusId)
            .OrderBy(h => h.Shift)
            .Select(h => new StaffShiftHoursDto(request.CampusId, h.Shift, h.StartTime, h.EndTime))
            .ToListAsync(cancellationToken);
    }
}
