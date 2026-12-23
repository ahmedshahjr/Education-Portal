using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>A campus visit booked from an admission enquiry. Holds the campus's public id, never its internal key.</summary>
public record CampusVisitDto(Guid CampusId, DateTimeOffset ScheduledAt, VisitStatus Status, string? Notes);
