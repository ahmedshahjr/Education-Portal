using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The numbered Transfer Certificate issued when a student leaves the school (the table <c>TransferCertificates</c>). The number
/// is <c>TC-YYYY-NNNN</c>, unique per school. Owned by the school and covered by the tenant query filter (SEC-AUTHZ-03).
/// </summary>
public class TransferCertificate : BaseAuditableEntity, ITenantOwned
{
    public const int NumberMaxLength = 20;

    private TransferCertificate()
    {
        // For EF Core.
        Number = string.Empty;
    }

    private TransferCertificate(int schoolId, int studentUserDetailsId, string number, DateOnly issuedOn)
    {
        SchoolId = schoolId;
        StudentUserDetailsId = studentUserDetailsId;
        Number = number;
        IssuedOn = issuedOn;
    }

    /// <summary>The number for the sequence of the year, for example <c>TC-2026-0001</c>.</summary>
    public static string NumberFor(int year, int sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(year);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);

        return $"TC-{year:0000}-{sequence:0000}";
    }

    public static TransferCertificate Create(int schoolId, int studentUserDetailsId, string number, DateOnly issuedOn)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(number.Length, NumberMaxLength);

        return new TransferCertificate(schoolId, studentUserDetailsId, number, issuedOn);
    }

    public int SchoolId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public string Number { get; private set; }

    public DateOnly IssuedOn { get; private set; }
}
