using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.SchoolPublicPage.Common;

namespace EducationPortal.Application.PublicSite.Queries.GetPublicSitePhoto;

/// <summary>
/// The image of one gallery photo on the school's published public page. Anonymous on purpose, like the page itself: the
/// photo must belong to the host's school, and nothing is returned while the page is a draft or the photo is deleted.
/// </summary>
public record GetPublicSitePhotoQuery
{
    /// <summary>The photo's public id, taken from the route.</summary>
    public Guid PhotoId { get; init; }
}

public class GetPublicSitePhotoQueryHandler(IApplicationDbContext context, ICurrentTenant tenant)
{
    /// <summary>Returns the image, or <c>null</c> when the host has no school, the page is not published, or the photo is not this school's.</summary>
    public async Task<SchoolPhotoContentDto?> Handle(GetPublicSitePhotoQuery request, CancellationToken cancellationToken)
    {
        if (!tenant.IsResolved)
        {
            return null;
        }

        var schoolId = tenant.SchoolId;

        var published = await context.SchoolProfiles
            .AsNoTracking()
            .AnyAsync(p => p.SchoolId == schoolId && p.IsPublished, cancellationToken);
        if (!published)
        {
            return null;
        }

        return await context.SchoolPhotos
            .AsNoTracking()
            .Where(p => p.SchoolId == schoolId && p.PublicId == request.PhotoId)
            .Select(p => new SchoolPhotoContentDto(p.Content, p.ContentType, p.Version))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
