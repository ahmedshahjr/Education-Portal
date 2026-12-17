using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>An admission enquiry as the staff of its campus see it. Holds no internal ids.</summary>
public record AdmissionEnquiryDto(
    Guid Id,
    Guid CampusId,
    ClassLevel? Level,
    EnquiryChannel Channel,
    EnquiryStatus Status,
    string ChildName,
    string ParentName,
    string Phone,
    string? Email,
    string? Message,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? ContactedAt,
    DateTimeOffset? ClosedAt);
