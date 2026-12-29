using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Queries.GetPostingQueue;

/// <summary>
/// Lists the fee postings to the general ledger (EDP-46), newest first, for the campuses the user may view. Needs the Accounting module
/// and the view right. Only the first 500 postings of each kind are read, so a long queue is filtered before it is listed.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.View)]
public record GetPostingQueueQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus's postings, or every campus the user may see when left out.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>Only postings in this status, or every status when left out.</summary>
    public FeePostingStatus? Status { get; init; }

    /// <summary>The first day queued (UTC), inclusive, or none.</summary>
    public DateOnly? From { get; init; }

    /// <summary>The last day queued (UTC), inclusive, or none.</summary>
    public DateOnly? To { get; init; }

    /// <summary>Only postings from this source module, or every source when left out. Fees is the only one queued today.</summary>
    public JournalSource? Source { get; init; }
}

public class GetPostingQueueQueryHandler
{
    public const int MaxRowsPerKind = 500;

    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;

    public GetPostingQueueQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<PostingQueueItemDto>> Handle(GetPostingQueueQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Accounting, AccessRight.View, cancellationToken);

        var campuses = await _context.Campuses
            .Where(c => c.SchoolId == schoolId)
            .Select(c => new { c.Id, c.PublicId })
            .ToDictionaryAsync(c => c.Id, c => c.PublicId, cancellationToken);

        int? campusId = null;
        if (request.CampusId is { } publicCampus)
        {
            campusId = campuses.Where(c => c.Value == publicCampus).Select(c => (int?)c.Key).FirstOrDefault();
            if (campusId is null)
            {
                return [];
            }
        }

        // A deleted campus is gone from every screen, so its postings are not listed either.
        var listed = campuses.Keys.Where(id => allowed == null || allowed.Contains(id)).ToList();

        var fromAt = request.From is { } from ? (DateTimeOffset?)new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) : null;
        var toAt = request.To is { } to ? (DateTimeOffset?)new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) : null;

        var invoices = await _context.FeePostings
            .AsNoTracking()
            .Where(p => p.SchoolId == schoolId)
            .Where(p => listed.Contains(p.CampusId))
            .Where(p => campusId == null || p.CampusId == campusId)
            .Where(p => request.Status == null || p.Status == request.Status)
            .Where(p => fromAt == null || p.Created >= fromAt)
            .Where(p => toAt == null || p.Created < toAt)
            .OrderByDescending(p => p.Created)
            .Take(MaxRowsPerKind)
            .Select(p => new
            {
                p.PublicId,
                p.CampusId,
                p.Created,
                p.Amount,
                p.Status,
                p.Attempts,
                p.LastError,
                VoucherNumber = p.JournalEntry != null ? p.JournalEntry.Number : null,
                VoucherId = p.JournalEntry != null ? (Guid?)p.JournalEntry.PublicId : null,
            })
            .ToListAsync(cancellationToken);

        var receipts = await _context.FeeReceiptPostings
            .AsNoTracking()
            .Where(p => p.SchoolId == schoolId)
            .Where(p => listed.Contains(p.CampusId))
            .Where(p => campusId == null || p.CampusId == campusId)
            .Where(p => request.Status == null || p.Status == request.Status)
            .Where(p => fromAt == null || p.Created >= fromAt)
            .Where(p => toAt == null || p.Created < toAt)
            .OrderByDescending(p => p.Created)
            .Take(MaxRowsPerKind)
            .Select(p => new
            {
                p.PublicId,
                p.CampusId,
                p.Created,
                p.Amount,
                p.Status,
                p.Attempts,
                p.LastError,
                VoucherNumber = p.JournalEntry != null ? p.JournalEntry.Number : null,
                VoucherId = p.JournalEntry != null ? (Guid?)p.JournalEntry.PublicId : null,
            })
            .ToListAsync(cancellationToken);

        var items = invoices.Select(p => new PostingQueueItemDto(p.PublicId, "Fees", "Invoice", campuses[p.CampusId], p.Created, p.Amount, p.Status, p.Attempts, p.LastError, p.VoucherNumber, p.VoucherId))
            .Concat(receipts.Select(p => new PostingQueueItemDto(p.PublicId, "Fees", "Receipt", campuses[p.CampusId], p.Created, p.Amount, p.Status, p.Attempts, p.LastError, p.VoucherNumber, p.VoucherId)));

        if (request.Source is { } source)
        {
            items = items.Where(i => i.Source == source.ToString());
        }

        return items.OrderByDescending(i => i.CreatedAt).ToList();
    }
}
