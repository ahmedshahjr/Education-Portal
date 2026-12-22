using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Queries.GetFeeAgingReport;

/// <summary>
/// The defaulter aging report (EDP-42): overdue balances in four buckets by days past due, for the campuses the user may see.
/// Filter by campus. Needs the Fees module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeAgingReportQuery
{
    public Guid? CampusId { get; init; }
}

public class GetFeeAgingReportQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _clock;

    public GetFeeAgingReportQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _clock = clock;
    }

    public async Task<FeeAgingReportDto> Handle(GetFeeAgingReportQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken);
        int? campusId = request.CampusId is { } publicId
            ? await _context.Campuses.ResolveIdAsync(publicId, cancellationToken)
            : null;

        return await FeeAgingReportBuilder.BuildAsync(_context, allowed, campusId, DataLockRules.Today(_clock), cancellationToken);
    }
}
