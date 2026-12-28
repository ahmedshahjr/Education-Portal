using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A discount or waiver for one student, proposed by an accountant and decided by an approver (the table <c>FeeConcessions</c>,
/// EDP-40). The requester cannot approve their own concession (segregation of duties). An approved concession applies to
/// billing from its valid dates (EDP-41). A decided concession is never deleted: it is revoked with a reason and an effective
/// date, and past invoices stay as they are.
/// </summary>
public class FeeConcession : BaseAuditableEntity, ITenantOwned
{
    public const int ReasonMaxLength = 500;
    public const int UserIdMaxLength = 450;
    public const int AcademicYearMaxLength = 9;

    private FeeConcession()
    {
        // For EF Core.
        Reason = string.Empty;
        ProposedBy = string.Empty;
    }

    private readonly List<FeeConcessionFeeHead> _feeHeads = [];

    /// <summary>
    /// Proposes a concession. A percentage is more than 0 and at most 100; an amount is more than 0. The valid dates are in order
    /// and the reason is required. <paramref name="feeHeadIds"/> are the fee heads it applies to (saved ids of the same school); an
    /// empty list means every fee head. A head may be named once.
    /// </summary>
    public static FeeConcession Propose(
        int schoolId,
        int campusId,
        int studentUserDetailsId,
        FeeConcessionKind kind,
        FeeDiscountType discountType,
        decimal value,
        DateOnly validFrom,
        DateOnly validTo,
        string academicYear,
        string reason,
        IReadOnlyCollection<int> feeHeadIds,
        string proposedBy)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        ArgumentException.ThrowIfNullOrWhiteSpace(proposedBy);
        if (!Enum.IsDefined(kind) || !Enum.IsDefined(discountType))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        if (discountType == FeeDiscountType.Percent)
        {
            if (value <= 0m || value > 100m)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "A percentage is more than 0 and at most 100.");
            }
        }
        else if (value <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "An amount is more than 0.");
        }

        if (validTo < validFrom)
        {
            throw new ArgumentException("The valid-to date is before the valid-from date.", nameof(validTo));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(academicYear);
        if (academicYear.Trim().Length > AcademicYearMaxLength)
        {
            throw new ArgumentException($"An academic year is at most {AcademicYearMaxLength} characters.", nameof(academicYear));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Trim().Length > ReasonMaxLength)
        {
            throw new ArgumentException($"A reason is at most {ReasonMaxLength} characters.", nameof(reason));
        }

        if (feeHeadIds.Any(id => id <= 0) || feeHeadIds.Distinct().Count() != feeHeadIds.Count)
        {
            throw new ArgumentException("Each named fee head is a saved head, named once.", nameof(feeHeadIds));
        }

        var concession = new FeeConcession
        {
            SchoolId = schoolId,
            CampusId = campusId,
            StudentUserDetailsId = studentUserDetailsId,
            Kind = kind,
            DiscountType = discountType,
            Value = value,
            ValidFrom = validFrom,
            ValidTo = validTo,
            AcademicYear = academicYear.Trim(),
            Status = FeeConcessionStatus.Pending,
            Reason = reason.Trim(),
            ProposedBy = proposedBy,
        };
        foreach (var feeHeadId in feeHeadIds)
        {
            concession._feeHeads.Add(FeeConcessionFeeHead.Create(schoolId, feeHeadId));
        }

        return concession;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    /// <summary>The student's person record (<see cref="UserDetails"/>).</summary>
    public int StudentUserDetailsId { get; private set; }

    public FeeConcessionKind Kind { get; private set; }

    public FeeConcessionStatus Status { get; private set; }

    public FeeDiscountType DiscountType { get; private set; }

    /// <summary>A percentage (0 to 100) or an amount, in the school's currency.</summary>
    public decimal Value { get; private set; }

    public DateOnly ValidFrom { get; private set; }

    public DateOnly ValidTo { get; private set; }

    /// <summary>The academic year the concession is for, such as 2026-27. Set when it is proposed; rows saved before it existed have none.</summary>
    public string AcademicYear { get; private set; } = string.Empty;

    public string Reason { get; private set; }

    /// <summary>The account that proposed it. An approver must be a different account.</summary>
    public string ProposedBy { get; private set; }

    /// <summary>The fee heads this concession applies to. Empty means every fee head.</summary>
    public IReadOnlyCollection<FeeConcessionFeeHead> FeeHeads => _feeHeads;

    public string? DecisionBy { get; private set; }

    public string? DecisionReason { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Approves a pending concession. The approver must differ from the proposer (checked by the use case and here).</summary>
    public void Approve(string approvedBy, string reason, DateTimeOffset at) => Decide(FeeConcessionStatus.Approved, approvedBy, reason, at);

    /// <summary>Rejects a pending concession with a mandatory reason.</summary>
    public void Reject(string rejectedBy, string reason, DateTimeOffset at) => Decide(FeeConcessionStatus.Rejected, rejectedBy, reason, at);

    /// <summary>
    /// Revokes an approved concession from an effective date: billing after that date no longer applies it. Invoices issued
    /// before stay unchanged.
    /// </summary>
    public void Revoke(string revokedBy, string reason, DateOnly effectiveDate, DateTimeOffset at)
    {
        if (Status != FeeConcessionStatus.Approved)
        {
            throw new InvalidOperationException("Only an approved concession can be revoked.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(revokedBy);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (effectiveDate <= ValidFrom)
        {
            throw new ArgumentException("A concession that has not started is rejected, not revoked.", nameof(effectiveDate));
        }

        var lastDay = effectiveDate.AddDays(-1);
        if (lastDay < ValidTo)
        {
            ValidTo = lastDay;
        }

        Status = FeeConcessionStatus.Revoked;
        DecisionBy = revokedBy;
        DecisionReason = reason.Trim();
        DecidedAt = at;
    }

    private void Decide(FeeConcessionStatus to, string by, string reason, DateTimeOffset at)
    {
        if (Status != FeeConcessionStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending concession can be approved or rejected.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(by);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (string.Equals(by, ProposedBy, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The proposer cannot decide their own concession.");
        }

        Status = to;
        DecisionBy = by;
        DecisionReason = reason.Trim();
        DecidedAt = at;
    }
}
