using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A boarder's out-pass from the hostel (EDP-72, table <c>hostel.HostelOutPasses</c>). Staff request it for a boarder and the guardian
/// who collects them. It is authorized only when the guardian's consent is recorded and the guardian may still collect the student
/// (fail closed, EDP-89). It is closed when the student returns. The row holds a minor's data: nobody deletes it by hand, and the
/// daily retention purge removes it 12 months after the boarder leaves (ADR-028). The change audit records every write.
/// </summary>
public class HostelOutPass : BaseAuditableEntity, ITenantOwned
{
    public const int ReasonMaxLength = 200;
    public const int AccountIdMaxLength = 450;

    private HostelOutPass()
    {
        // For EF Core.
        Reason = string.Empty;
    }

    private HostelOutPass(int schoolId, int campusId, int studentUserDetailsId, int guardianUserDetailsId, string reason, DateTimeOffset outAt, DateTimeOffset expectedReturnAt)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        StudentUserDetailsId = studentUserDetailsId;
        GuardianUserDetailsId = guardianUserDetailsId;
        Reason = reason;
        OutAt = outAt;
        ExpectedReturnAt = expectedReturnAt;
        Status = OutPassStatus.Requested;
    }

    /// <summary>Asks for an out-pass. Every id must be a saved row; the return time must be after the time out.</summary>
    public static HostelOutPass Request(int schoolId, int campusId, int studentUserDetailsId, int guardianUserDetailsId, string reason, DateTimeOffset outAt, DateTimeOffset expectedReturnAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(guardianUserDetailsId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reason.Trim().Length, ReasonMaxLength, nameof(reason));
        if (studentUserDetailsId == guardianUserDetailsId)
        {
            throw new ArgumentException("A student cannot collect themselves.", nameof(guardianUserDetailsId));
        }

        if (expectedReturnAt <= outAt)
        {
            throw new ArgumentException("The expected return must be after the time out.", nameof(expectedReturnAt));
        }

        return new HostelOutPass(schoolId, campusId, studentUserDetailsId, guardianUserDetailsId, reason.Trim(), outAt, expectedReturnAt);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    /// <summary>The guardian who collects the student. Checked against <see cref="ParentStudent.CanCollectStudent"/> when requested and again when authorized.</summary>
    public int GuardianUserDetailsId { get; private set; }

    public string Reason { get; private set; }

    public OutPassStatus Status { get; private set; }

    public DateTimeOffset OutAt { get; private set; }

    public DateTimeOffset ExpectedReturnAt { get; private set; }

    /// <summary>When the guardian's consent was recorded. Set only on authorization.</summary>
    public DateTimeOffset? ConsentRecordedAt { get; private set; }

    /// <summary>The account of the staff member who recorded the consent and authorized the pass. Set only on authorization.</summary>
    public string? ConsentRecordedByAccountId { get; private set; }

    public DateTimeOffset? ReturnedAt { get; private set; }

    /// <summary>Records the guardian's consent and moves a requested pass to authorized. Only a requested pass can be authorized.</summary>
    public void Authorize(DateTimeOffset consentRecordedAt, string recordedByAccountId)
    {
        if (Status != OutPassStatus.Requested)
        {
            throw new InvalidOperationException("Only a requested out-pass can be authorized.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(recordedByAccountId);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(recordedByAccountId.Length, AccountIdMaxLength, nameof(recordedByAccountId));

        Status = OutPassStatus.Authorized;
        ConsentRecordedAt = consentRecordedAt;
        ConsentRecordedByAccountId = recordedByAccountId;
    }

    /// <summary>Closes an authorized pass when the student is back.</summary>
    public void MarkReturned(DateTimeOffset returnedAt)
    {
        if (Status != OutPassStatus.Authorized)
        {
            throw new InvalidOperationException("Only an authorized out-pass can be closed.");
        }

        Status = OutPassStatus.Returned;
        ReturnedAt = returnedAt;
    }
}
