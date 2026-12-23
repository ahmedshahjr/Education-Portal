namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// One aging bucket: how many invoices fall in it and their outstanding balance. Bucket is a fixed code: <c>current</c> (not yet
/// due), or <c>1-30</c>, <c>31-60</c> or <c>61+</c> days past due. The screen names them.
/// </summary>
public record FeeAgingBucketDto(string Bucket, int Count, decimal Amount);

/// <summary>An overdue invoice with its balance and how long it has been overdue. No student names: the report carries no personal data.</summary>
public record FeeAgingRowDto(
    Guid InvoiceId,
    string InvoiceNumber,
    Guid CampusId,
    DateOnly DueDate,
    int DaysPastDue,
    decimal Balance,
    string Bucket);

/// <summary>The defaulter aging report: the four buckets, always all present, and the overdue invoices behind them, most overdue first.</summary>
public record FeeAgingReportDto(IReadOnlyList<FeeAgingBucketDto> Buckets, IReadOnlyList<FeeAgingRowDto> Rows);
