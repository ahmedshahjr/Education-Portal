using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A request to change a staff member's bank account (EDP-52), with owner dual control: the person who requests it
/// (<see cref="BaseAuditableEntity.CreatedBy"/>) can never approve it. One request may be pending per staff member. The
/// account is stored only encrypted, with its last four characters and blind index.
/// </summary>
public class StaffIbanChange : BaseAuditableEntity, ITenantOwned
{
    private StaffIbanChange()
    {
        // For EF Core.
        IbanEncrypted = string.Empty;
        IbanLast4 = string.Empty;
        IbanBlindIndex = string.Empty;
    }

    private StaffIbanChange(int schoolId, int campusId, int staffProfileId, string encrypted, string last4, string blindIndex)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        StaffProfileId = staffProfileId;
        IbanEncrypted = encrypted;
        IbanLast4 = last4;
        IbanBlindIndex = blindIndex;
        Status = IbanChangeStatus.Pending;
    }

    /// <summary>Records a request for a new bank account, already encrypted.</summary>
    public static StaffIbanChange Request(int schoolId, int campusId, int staffProfileId, string encrypted, string last4, string blindIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(staffProfileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(encrypted);
        ArgumentException.ThrowIfNullOrWhiteSpace(last4);
        ArgumentException.ThrowIfNullOrWhiteSpace(blindIndex);
        return new StaffIbanChange(schoolId, campusId, staffProfileId, encrypted, last4, blindIndex);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int StaffProfileId { get; private set; }

    public string IbanEncrypted { get; private set; }

    public string IbanLast4 { get; private set; }

    public string IbanBlindIndex { get; private set; }

    public IbanChangeStatus Status { get; private set; }

    public string? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Approves or rejects a pending request. Only someone other than the requester may decide it.</summary>
    public void Decide(bool approve, string deciderUserId, DateTimeOffset decidedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deciderUserId);
        if (Status != IbanChangeStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending bank account change can be decided.");
        }

        if (string.Equals(deciderUserId, CreatedBy, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The person who requested a bank account change cannot decide it.");
        }

        Status = approve ? IbanChangeStatus.Approved : IbanChangeStatus.Rejected;
        DecidedBy = deciderUserId;
        DecidedAt = decidedAt;
    }
}
