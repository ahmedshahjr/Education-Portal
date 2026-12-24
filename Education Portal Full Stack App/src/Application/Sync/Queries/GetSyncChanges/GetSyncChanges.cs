using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Sync.Queries.GetSyncChanges;

/// <summary>
/// The pull direction of the campus sync (EDP-69): the fee invoices of a campus changed after the watermark the device last
/// received. The watermark is the time of the last change sent; only changes strictly after it are returned, so a device that
/// asks again with the returned watermark gets only what is new. Each pull is written to the batch log. Carries no personal
/// data: students are not named. Needs the Fees module with the View right on the campus; another school's campus is not found.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetSyncChangesQuery
{
    /// <summary>The campus's public id.</summary>
    public Guid CampusId { get; init; }

    /// <summary>The watermark from the last pull, or null for the first pull.</summary>
    public DateTimeOffset? Since { get; init; }
}

/// <summary>One changed invoice. It carries public ids and money figures, never personal data.</summary>
public record SyncInvoiceChangeDto(
    Guid FeeInvoiceId,
    string Number,
    string BillingPeriod,
    DateOnly DueDate,
    decimal Net,
    decimal Paid,
    decimal Balance,
    FeeInvoiceStatus Status,
    DateTimeOffset ChangedAt);

/// <summary>The changes since the watermark. <see cref="Watermark"/> is the time of the last change, or the asked watermark when nothing changed.</summary>
public record SyncChangesDto(IReadOnlyList<SyncInvoiceChangeDto> Changes, DateTimeOffset? Watermark);

public class GetSyncChangesQueryValidator : AbstractValidator<GetSyncChangesQuery>
{
    public GetSyncChangesQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).WithMessage(_ => ValidationMessages.SyncIdRequired);
    }
}

public class GetSyncChangesQueryHandler
{
    /// <summary>The most changes one pull returns.</summary>
    public const int MaxRows = 500;

    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetSyncChangesQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<SyncChangesDto> Handle(GetSyncChangesQuery request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Fees, AccessRight.View, cancellationToken);
        var schoolId = await _context.Campuses
            .Where(c => c.Id == campusId)
            .Select(c => c.SchoolId)
            .SingleAsync(cancellationToken);

        var invoices = _context.FeeInvoices.Where(i => i.CampusId == campusId);
        if (request.Since is { } since)
        {
            invoices = invoices.Where(i => i.LastModified > since);
        }

        var changes = await invoices
            .OrderBy(i => i.LastModified)
            .ThenBy(i => i.Id)
            .Take(MaxRows)
            .Select(i => new SyncInvoiceChangeDto(i.PublicId, i.Number, i.BillingPeriod, i.DueDate, i.Net, i.Paid, i.Balance, i.Status, i.LastModified))
            .ToListAsync(cancellationToken);

        _context.SyncBatchLogs.Add(SyncBatchLog.RecordPull(schoolId, campusId, request.Since, changes.Count));
        await _context.SaveChangesAsync(cancellationToken);

        var watermark = changes.Count > 0 ? changes[^1].ChangedAt : request.Since;
        return new SyncChangesDto(changes, watermark);
    }
}
