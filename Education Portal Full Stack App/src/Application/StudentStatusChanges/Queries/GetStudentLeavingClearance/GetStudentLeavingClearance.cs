using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentStatusChanges.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentStatusChanges.Queries.GetStudentLeavingClearance;

/// <summary>What still blocks a student from leaving the school (EDP-30). The principal reads it before a withdrawal.</summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Approve)]
public record GetStudentLeavingClearanceQuery(Guid StudentId);

public class GetStudentLeavingClearanceQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;

    public GetStudentLeavingClearanceQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
    }

    public async Task<StudentLeavingBlockersDto> Handle(GetStudentLeavingClearanceQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var profile = await StudentLeavingAccess.FindStudentAsync(_context, schoolId, request.StudentId, cancellationToken);
        await StudentLeavingAccess.EnsureEnrolledCampusesAsync(_context, _campusAccess, schoolId, profile, request.StudentId, AccessRight.Approve, cancellationToken);

        return await StudentLeavingBlockers.ReadAsync(_context, profile.UserDetailsId, cancellationToken);
    }
}
