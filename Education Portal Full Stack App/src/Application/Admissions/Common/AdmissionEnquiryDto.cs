using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>
/// An admission enquiry as the staff of its campus see it. Holds no internal ids. <see cref="Code"/> is the reference the
/// school quotes (<c>ENQ-YYYY-NNNN</c>); <see cref="AssignedOfficerId"/> is the staff member who handles it, or <c>null</c>;
/// <see cref="NextFollowUpAt"/> is the earliest planned follow-up still ahead, or <c>null</c> (EDP-28).
/// </summary>
public record AdmissionEnquiryDto(
    Guid Id,
    string Code,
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
    DateTimeOffset? ClosedAt,
    Guid? AssignedOfficerId,
    string? AssignedOfficerName,
    DateTimeOffset? NextFollowUpAt,
    string CampusName);
