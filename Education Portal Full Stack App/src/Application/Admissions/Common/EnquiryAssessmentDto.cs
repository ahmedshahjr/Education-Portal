using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>A test or interview of an admission enquiry as the staff of its campus see it. Holds no internal ids.</summary>
public record EnquiryAssessmentDto(
    Guid Id,
    AssessmentKind Kind,
    AssessmentStatus Status,
    DateTimeOffset ScheduledAt,
    decimal MaxMarks,
    decimal? Score,
    string? InterviewerRemarks);
