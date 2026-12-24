using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentStatusChanges.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentStatusChanges.Queries.GetStudentTransferCertificates;

/// <summary>The Transfer Certificates issued to a student, newest number last (EDP-30).</summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.View)]
public record GetStudentTransferCertificatesQuery(Guid StudentId);

/// <summary>One issued certificate in a list.</summary>
public sealed record TransferCertificateItemDto(string Number, DateOnly IssuedOn);

public class GetStudentTransferCertificatesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;

    public GetStudentTransferCertificatesQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<TransferCertificateItemDto>> Handle(GetStudentTransferCertificatesQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var profile = await StudentLeavingAccess.FindStudentAsync(_context, schoolId, request.StudentId, cancellationToken);
        await StudentLeavingAccess.EnsureEnrolledCampusesAsync(_context, _campusAccess, schoolId, profile, request.StudentId, AccessRight.View, cancellationToken);

        return await _context.TransferCertificates
            .Where(t => t.StudentUserDetailsId == profile.UserDetailsId)
            .OrderBy(t => t.Number)
            .Select(t => new TransferCertificateItemDto(t.Number, t.IssuedOn))
            .ToListAsync(cancellationToken);
    }
}
