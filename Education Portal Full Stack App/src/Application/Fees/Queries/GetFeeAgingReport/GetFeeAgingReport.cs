using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Queries.GetFeeAgingReport;

/// <summary>
/// The defaulter aging report (EDP-42): one row per student with the balance in each bucket, for the campuses the user may see.
/// Filter by campus, by section name, and by one aging bucket (<c>current</c>, <c>1-30</c>, <c>31-60</c> or <c>61+</c>).
/// Needs the Fees module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeAgingReportQuery
{
    public Guid? CampusId { get; init; }

    /// <summary>Only students in a section with this name (in the invoice's year and campus).</summary>
    public string? Section { get; init; }

    /// <summary>Only the balances in this aging bucket code.</summary>
    public string? Bucket { get; init; }

    /// <summary>Only invoices due on or after this UTC day.</summary>
    public DateTimeOffset? DueFrom { get; init; }

    /// <summary>Only invoices due on or before this UTC day.</summary>
    public DateTimeOffset? DueTo { get; init; }

    /// <summary>Only students whose latest receipt was paid by this mode. Students with no receipt show only when no mode is picked.</summary>
    public PaymentMethod? Method { get; init; }
}

public class GetFeeAgingReportQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public GetFeeAgingReportQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<FeeAgingReportDto> Handle(GetFeeAgingReportQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken);
        int? campusId = request.CampusId is { } publicId
            ? await _context.Campuses.ResolveIdAsync(publicId, cancellationToken)
            : null;

        var report = await FeeAgingReportBuilder.BuildAsync(
            _context,
            allowed,
            campusId,
            new FeeAgingFilter(request.Section, request.Bucket, request.DueFrom, request.DueTo, request.Method),
            DataLockRules.Today(_clock),
            cancellationToken);

        var (currencyCode, currencyDecimals) = await SchoolCurrency.FindAsync(_context, _tenant.SchoolId, cancellationToken);
        return report with { CurrencyCode = currencyCode, CurrencyDecimals = currencyDecimals };
    }
}
