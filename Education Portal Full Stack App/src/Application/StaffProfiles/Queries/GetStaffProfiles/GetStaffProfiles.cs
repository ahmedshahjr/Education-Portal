using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Queries.GetStaffProfiles;

/// <summary>
/// The staff directory of the school (EDP-52): the staff of the campuses the user may see, optionally on one track or at one
/// campus. Needs the HR &amp; Payroll module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetStaffProfilesQuery
{
    /// <summary>Only one track. Optional.</summary>
    public StaffTrack? Track { get; init; }

    /// <summary>Only one campus. Optional.</summary>
    public Guid? CampusId { get; init; }
}

public class GetStaffProfilesQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetStaffProfilesQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<StaffProfileListItemDto>> Handle(GetStaffProfilesQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.HrPayroll, AccessRight.View, cancellationToken))?.ToList();
        int? campusFilter = null;
        if (request.CampusId is not null)
        {
            campusFilter = await _context.Campuses.ResolveIdAsync(request.CampusId.Value, cancellationToken);
        }

        var track = request.Track;

        return await (
            from staff in _context.StaffProfiles.AsNoTracking()
            where staff.SchoolId == schoolId
                && (allowed == null || allowed.Contains(staff.CampusId))
                && (campusFilter == null || staff.CampusId == campusFilter)
                && (track == null || staff.Track == track)
            join person in _context.UserDetails.AsNoTracking() on staff.UserDetailsId equals person.Id
            join campus in _context.Campuses.AsNoTracking() on staff.CampusId equals campus.Id
            orderby person.LastName, person.FirstName
            select new StaffProfileListItemDto
            {
                Id = staff.PublicId,
                PersonId = person.PublicId,
                EmployeeCode = staff.EmployeeCode,
                FirstName = person.FirstName,
                LastName = person.LastName,
                Track = staff.Track,
                CampusName = campus.Name,
                ContractType = staff.ContractType,
                Department = staff.Department,
                MaxWeeklyPeriods = staff.MaxWeeklyPeriods,
                JoiningDate = staff.JoiningDate,
            }).ToListAsync(cancellationToken);
    }
}
