using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Queries.GetSalaryChanges;

/// <summary>The salary change requests of one staff member, newest first (EDP-52). Needs the HR &amp; Payroll module and the View right on the member's campus.</summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetSalaryChangesQuery
{
    public Guid StaffId { get; init; }
}

public class GetSalaryChangesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetSalaryChangesQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<SalaryChangeDto>> Handle(GetSalaryChangesQuery request, CancellationToken cancellationToken)
    {
        var profileId = await _context.StaffProfiles.ResolveIdAsync(request.StaffId, cancellationToken);
        var campusId = await _context.StaffProfiles.AsNoTracking().Where(s => s.Id == profileId).Select(s => s.CampusId).FirstAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        return await _context.StaffSalaryChanges.AsNoTracking()
            .Where(c => c.StaffProfileId == profileId)
            .OrderByDescending(c => c.Created)
            .Select(c => new SalaryChangeDto
            {
                Id = c.PublicId,
                Amount = c.Amount,
                Status = c.Status,
                RequestedAt = c.Created,
                DecidedAt = c.DecidedAt,
            })
            .ToListAsync(cancellationToken);
    }
}
