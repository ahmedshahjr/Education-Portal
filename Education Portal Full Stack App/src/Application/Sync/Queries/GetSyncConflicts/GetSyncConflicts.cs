using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Sync.Queries.GetSyncConflicts;

/// <summary>
/// The conflict inbox of a campus (EDP-22): the dual-payment conflicts the campus sync raised (EDP-69), newest first. A conflict
/// is listed only for a campus the user may act on with the View right in the OfflineSync module; another school's campus
/// is not found, and another campus of the same school is refused with 403. Each conflict carries its resolution, if the accountant
/// closed it.
/// </summary>
[Authorize(Module = ModuleCode.OfflineSync, Right = AccessRight.View)]
public record GetSyncConflictsQuery
{
    /// <summary>The campus's public id.</summary>
    public Guid CampusId { get; init; }
}

/// <summary>One conflict. It carries public ids and the numbers the accountant sees on the receipts, never personal data.</summary>
public record SyncConflictDto(
    Guid ConflictId,
    Guid FeeInvoiceId,
    string InvoiceNumber,
    string ReceiptNumber,
    decimal ExcessAmount,
    DateTimeOffset DetectedAt,
    ConflictResolution? Resolution,
    DateTimeOffset? ResolvedAt);

public class GetSyncConflictsQueryValidator : AbstractValidator<GetSyncConflictsQuery>
{
    public GetSyncConflictsQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).WithMessage(_ => ValidationMessages.SyncIdRequired);
    }
}

public class GetSyncConflictsQueryHandler
{
    /// <summary>The most conflicts one request returns.</summary>
    public const int MaxRows = 200;

    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetSyncConflictsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<SyncConflictDto>> Handle(GetSyncConflictsQuery request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.OfflineSync, AccessRight.View, cancellationToken);

        // The joins are tenant-filtered too, so a receipt or invoice of another school is never read.
        return await (from c in _context.DualPaymentConflicts
                      join i in _context.FeeInvoices on c.FeeInvoiceId equals i.Id
                      join r in _context.FeeReceipts on c.FeeReceiptId equals r.Id
                      where c.CampusId == campusId
                      orderby c.DetectedAt descending, c.Id descending
                      select new SyncConflictDto(c.PublicId, i.PublicId, i.Number, r.Number, c.ExcessAmount, c.DetectedAt, c.Resolution, c.ResolvedAt))
            .Take(MaxRows)
            .ToListAsync(cancellationToken);
    }
}
