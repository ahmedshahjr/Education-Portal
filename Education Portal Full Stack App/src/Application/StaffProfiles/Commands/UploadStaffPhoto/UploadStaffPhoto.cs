using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.SchoolPublicPage.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Commands.UploadStaffPhoto;

/// <summary>
/// Sets or replaces a staff member's photo (EDP-52): a PNG, JPEG or WebP by its bytes, at most 2 MB. Needs the HR &amp;
/// Payroll module and the Edit right on the member's campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Edit)]
public record UploadStaffPhotoCommand
{
    public Guid Id { get; init; }

    public byte[] Content { get; init; } = [];
}

public class UploadStaffPhotoCommandValidator : AbstractValidator<UploadStaffPhotoCommand>
{
    public UploadStaffPhotoCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Content)
            .Must(SchoolPhotoRules.IsAcceptable)
            .WithMessage(_ => ValidationMessages.PhotoNotAcceptable);
    }
}

public class UploadStaffPhotoCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public UploadStaffPhotoCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task Handle(UploadStaffPhotoCommand request, CancellationToken cancellationToken)
    {
        var profileId = await _context.StaffProfiles.ResolveIdAsync(request.Id, cancellationToken);
        var profile = await _context.StaffProfiles.AsNoTracking().FirstAsync(s => s.Id == profileId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(profile.CampusId, ModuleCode.HrPayroll, AccessRight.Edit, cancellationToken);

        var photo = await _context.StaffPhotos.FirstOrDefaultAsync(p => p.StaffProfileId == profileId, cancellationToken);
        if (photo is null)
        {
            _context.StaffPhotos.Add(StaffPhoto.Create(profile.SchoolId, profile.CampusId, profile.Id, request.Content));
        }
        else
        {
            photo.Replace(request.Content);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
