using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.PublicSite.Common;
using EducationPortal.Application.SchoolPublicPage.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.PublicSite.Queries.GetPublicSite;

/// <summary>
/// The public microsite of the school that owns the request's domain. Anonymous on purpose: it needs no module and no
/// right, but it returns nothing unless the school has published its page (AGENTS.md section 2, EDP-73).
/// </summary>
public record GetPublicSiteQuery;

public class GetPublicSiteQueryHandler(IApplicationDbContext context, ICurrentTenant tenant)
{
    /// <summary>Returns the published page, or <c>null</c> when the host has no school or the page is a draft.</summary>
    public async Task<PublicSiteDto?> Handle(GetPublicSiteQuery request, CancellationToken cancellationToken)
    {
        if (!tenant.IsResolved)
        {
            return null;
        }

        var schoolId = tenant.SchoolId;

        var profile = await context.SchoolProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.SchoolId == schoolId && p.IsPublished, cancellationToken);
        if (profile is null)
        {
            return null;
        }

        var schoolName = await context.Schools
            .AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => s.Name)
            .SingleAsync(cancellationToken);

        var campuses = await context.Campuses
            .AsNoTracking()
            .Where(c => c.SchoolId == schoolId)
            .OrderBy(c => c.Name)
            .Select(c => new PublicCampusDto(
                c.PublicId,
                c.Name,
                c.Address,
                c.Website,
                c.Phones.OrderBy(p => p.Position).Select(p => p.Number).ToList()))
            .ToListAsync(cancellationToken);

        var curricula = await context.SchoolCurricula
            .AsNoTracking()
            .Where(c => c.SchoolId == schoolId)
            .OrderBy(c => c.Kind)
            .Select(c => c.Kind)
            .ToListAsync(cancellationToken);

        var facilities = await context.SchoolFacilities
            .AsNoTracking()
            .Where(f => f.SchoolId == schoolId)
            .OrderBy(f => f.Kind)
            .Select(f => new PublicFacilityDto(f.Kind, f.Description))
            .ToListAsync(cancellationToken);

        // Closed classes are not offered to visitors. A fee appears only when the school shows fees and the class does too.
        var offerings = await context.ClassOfferings
            .AsNoTracking()
            .Where(o => o.SchoolId == schoolId && o.Status != AdmissionStatus.Closed)
            .OrderBy(o => o.Level)
            .Select(o => new { o.PublicId, o.CampusId, o.Level, o.AcademicYear, o.Status, o.ShowFee, o.MonthlyFee, o.CurrencyCode })
            .ToListAsync(cancellationToken);

        var campusIds = await CampusPublicIds.ForSchoolAsync(context, schoolId, cancellationToken);

        // The gallery: a whole-school photo is stored once per campus and shown once. The bytes are not loaded here.
        var photos = (await context.SchoolPhotos
            .AsNoTracking()
            .Where(p => p.SchoolId == schoolId)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Id)
            .Select(p => new { p.PublicId, p.WholeSchoolKey, p.Kind, p.Caption, p.ContentType, p.Version })
            .ToListAsync(cancellationToken))
            .DistinctBy(p => p.WholeSchoolKey ?? p.PublicId)
            .Select(p => new PublicPhotoDto(p.PublicId, p.Kind, p.Caption, p.ContentType, p.Version))
            .ToList();

        return new PublicSiteDto(
            schoolName,
            profile.Tagline,
            profile.About,
            profile.EstablishedYear,
            profile.GenderPolicy,
            profile.VisitingHours,
            profile.VirtualTourUrl,
            campuses,
            curricula,
            facilities,
            offerings
                .Where(o => campusIds.ContainsKey(o.CampusId))
                .Select(o => new PublicClassOfferingDto(
                    o.PublicId,
                    campusIds[o.CampusId],
                    o.Level,
                    o.AcademicYear,
                    o.Status,
                    profile.ShowFeeOnPublicPage && o.ShowFee ? o.MonthlyFee : null,
                    o.CurrencyCode))
                .ToList(),
            photos);
    }
}
