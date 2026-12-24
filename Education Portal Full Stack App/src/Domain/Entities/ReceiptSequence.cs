using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The last receipt number a campus issued in one month (the table <c>ReceiptSequences</c>, EDP-69). One row per school, campus
/// and month. The row is created and moved only by the database function <c>fees.next_receipt_sequence</c>, which adds one in
/// a single statement, so two payments taken at once never get the same number. The count starts again at 1 every month, so
/// a receipt number reads <c>RCP-{campus code}-{yyyyMM}-{sequence}</c>.
/// </summary>
public class ReceiptSequence : BaseAuditableEntity, ITenantOwned
{
    private ReceiptSequence()
    {
        // For EF Core. The database function creates and moves the rows.
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    /// <summary>The month the count belongs to, as yyyyMM (for example 202612).</summary>
    public int PeriodKey { get; private set; }

    /// <summary>The last number issued in that month on that campus.</summary>
    public int LastNumber { get; private set; }
}
