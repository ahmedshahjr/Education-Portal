using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>One follow-up of an admission enquiry (a call, email, visit or note) as the enquiry's campus staff see it.</summary>
public record EnquiryFollowUpDto(FollowUpKind Kind, string Note, DateTimeOffset OccurredAt);
