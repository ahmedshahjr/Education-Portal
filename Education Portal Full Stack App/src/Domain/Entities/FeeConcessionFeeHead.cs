using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A fee head that a fee concession applies to (the table <c>FeeConcessionFeeHeads</c>, EDP-40). A concession with no rows applies
/// to every fee head. Owned by the school (<see cref="SchoolId"/>) and covered by the tenant query filter (SEC-AUTHZ-03).
/// </summary>
public class FeeConcessionFeeHead : BaseAuditableEntity, ITenantOwned
{
    private FeeConcessionFeeHead()
    {
        // For EF Core.
    }

    /// <summary>Names a fee head of the same school for a concession. Both ids must be saved rows (positive).</summary>
    public static FeeConcessionFeeHead Create(int schoolId, int feeHeadId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(feeHeadId);

        return new FeeConcessionFeeHead { SchoolId = schoolId, FeeHeadId = feeHeadId };
    }

    public int SchoolId { get; private set; }

    public int FeeConcessionId { get; private set; }

    public int FeeHeadId { get; private set; }
}
