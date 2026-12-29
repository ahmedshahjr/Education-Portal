using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Queries.GetStaffPhoto;

/// <summary>A staff photo's image with its checked type.</summary>
public record StaffPhotoContent(byte[] Content, string ContentType, string Version);

/// <summary>Reads a staff member's photo, or <c>null</c> when there is none. Needs the View right on the member's campus.</summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetStaffPhotoQuery
{
    public Guid Id { get; init; }
}

public class GetStaffPhotoQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetStaffPhotoQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<StaffPhotoContent?> Handle(GetStaffPhotoQuery request, CancellationToken cancellationToken)
    {
        var profileId = await _context.StaffProfiles.ResolveIdAsync(request.Id, cancellationToken);
        var campusId = await _context.StaffProfiles.AsNoTracking().Where(s => s.Id == profileId).Select(s => s.CampusId).FirstAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        return await _context.StaffPhotos.AsNoTracking()
            .Where(p => p.StaffProfileId == profileId)
            .Select(p => new StaffPhotoContent(p.Content, p.ContentType, p.Version))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
