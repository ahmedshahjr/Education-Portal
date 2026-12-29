using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>How an enquiry is read for the screens: the same shape for the list and for one enquiry.</summary>
internal static class AdmissionEnquiryProjection
{
    /// <summary>
    /// Projects the enquiries with their campus, officer and next follow-up, which is the earliest planned contact still ahead
    /// of <paramref name="now"/>. The order of <paramref name="query"/> is kept.
    /// </summary>
    public static IQueryable<AdmissionEnquiryDto> ToDtos(this IQueryable<AdmissionEnquiry> query, IApplicationDbContext context, DateTimeOffset now) =>
        query.Select(e => new AdmissionEnquiryDto(
            e.PublicId,
            e.Code,
            context.Campuses.Where(c => c.Id == e.CampusId).Select(c => c.PublicId).First(),
            context.Campuses.Where(c => c.Id == e.CampusId).Select(c => c.Name).First(),
            e.Level,
            e.Channel,
            e.Status,
            e.ChildName,
            e.ParentName,
            e.Phone,
            e.Email,
            e.Message,
            e.SubmittedAt,
            e.ContactedAt,
            e.ClosedAt,
            context.UserDetails
                .Where(u => u.Id == e.AssignedToUserDetailsId)
                .Select(u => (Guid?)u.PublicId)
                .FirstOrDefault(),
            context.UserDetails
                .Where(u => u.Id == e.AssignedToUserDetailsId)
                .Select(u => u.FirstName + " " + u.LastName)
                .FirstOrDefault(),
            context.EnquiryFollowUps
                .Where(f => f.EnquiryId == e.Id && f.ScheduledFor != null && f.ScheduledFor >= now)
                .Min(f => f.ScheduledFor)));
}
