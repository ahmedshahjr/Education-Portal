using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// One aging bucket: how many invoices fall in it and their outstanding balance. Bucket is a fixed code: <c>current</c> (not yet
/// due), or <c>1-30</c>, <c>31-60</c> or <c>61+</c> days past due. The screen names them.
/// </summary>
public record FeeAgingBucketDto(string Bucket, int Count, decimal Amount);

/// <summary>
/// One student's outstanding balance in the four buckets, with the total. Carries the student's name, admission number and
/// section (the ticket's "Student &amp; Section" column), and no guardian or contact details (EDP-42, personal data minimisation).
/// </summary>
public record FeeAgingStudentRowDto(
    Guid StudentId,
    string? StudentNumber,
    string? Section,
    decimal Current,
    decimal Overdue1To30,
    decimal Overdue31To60,
    decimal Overdue61Plus,
    decimal Total,
    string? LastPaymentMethod,
    string StudentName);

/// <summary>The defaulter aging report: the four buckets, always all present, and one row per student with a balance, sorted by student number.</summary>
public record FeeAgingReportDto(
    IReadOnlyList<FeeAgingBucketDto> Buckets,
    IReadOnlyList<FeeAgingStudentRowDto> Rows,
    string? CurrencyCode,
    int CurrencyDecimals);
