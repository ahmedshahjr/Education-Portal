using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Commands.DeleteStaffPhoto;

/// <summary>Removes a staff member's photo (EDP-52). Needs the Edit right on the member's campus.</summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Edit)]
public record DeleteStaffPhotoCommand
{
    public Guid Id { get; init; }
}

public class DeleteStaffPhotoCommandValidator : AbstractValidator<DeleteStaffPhotoCommand>
{
    public DeleteStaffPhotoCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
    }
}

public class DeleteStaffPhotoCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public DeleteStaffPhotoCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task Handle(DeleteStaffPhotoCommand request, CancellationToken cancellationToken)
    {
        var profileId = await _context.StaffProfiles.ResolveIdAsync(request.Id, cancellationToken);
        var campusId = await _context.StaffProfiles.AsNoTracking().Where(s => s.Id == profileId).Select(s => s.CampusId).FirstAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Edit, cancellationToken);

        var photo = await _context.StaffPhotos.FirstOrDefaultAsync(p => p.StaffProfileId == profileId, cancellationToken);
        if (photo is not null)
        {
            _context.StaffPhotos.Remove(photo);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
