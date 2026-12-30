using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Queries.GetJournalVoucher;

/// <summary>One voucher with its lines. A user without the view right on the voucher's campus is refused. Needs the Accounting module.</summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.View)]
public record GetJournalVoucherQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid VoucherId { get; init; }
}

public class GetJournalVoucherQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;

    public GetJournalVoucherQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant, IUser user)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _user = user;
    }

    public async Task<JournalVoucherDetailDto> Handle(GetJournalVoucherQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var entry = await _context.JournalEntries
            .AsNoTracking()
            .Include(e => e.Lines)
            .FirstOrDefaultAsync(e => e.SchoolId == schoolId && e.PublicId == request.VoucherId, cancellationToken);
        Guard.Against.NotFound(request.VoucherId, entry);

        await _campusAccess.EnsureCampusAsync(entry.CampusId, ModuleCode.Accounting, AccessRight.View, cancellationToken);

        // Empty when the campus has since been deleted: the voucher stays readable.
        var campus = await _context.Campuses.AsNoTracking().Where(c => c.Id == entry.CampusId).Select(c => c.PublicId).SingleOrDefaultAsync(cancellationToken);
        var reversesPublicId = entry.ReversesId is { } reversedId
            ? await _context.JournalEntries.AsNoTracking().Where(e => e.Id == reversedId).Select(e => (Guid?)e.PublicId).SingleAsync(cancellationToken)
            : null;

        var reversal = await _context.JournalEntries
            .AsNoTracking()
            .Where(e => e.ReversesId == entry.Id)
            .Select(e => new { e.PublicId, e.Number, e.Created })
            .FirstOrDefaultAsync(cancellationToken);
        var audit = new VoucherAuditDto(
            entry.Created,
            entry.ReversalReason,
            reversal?.PublicId,
            reversal?.Number,
            reversal?.Created,
            entry.CreatedBy is not null && entry.CreatedBy == _user.Id);

        var accountIds = entry.Lines.Select(l => l.LedgerAccountId).ToList();
        var accounts = await _context.LedgerAccounts
            .AsNoTracking()
            .Where(a => accountIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, cancellationToken);

        var voucher = new JournalVoucherDto(
            entry.PublicId,
            entry.Number,
            entry.Type,
            entry.EntryDate,
            campus,
            entry.Narration,
            entry.Amount,
            entry.Source,
            entry.Status,
            reversesPublicId,
            entry.ApprovedAt);

        var lines = entry.Lines
            .OrderBy(l => l.Position)
            .Select(l => new JournalVoucherLineDto(accounts[l.LedgerAccountId].PublicId, accounts[l.LedgerAccountId].Code, accounts[l.LedgerAccountId].Name, l.Debit, l.Credit))
            .ToList();

        return new JournalVoucherDetailDto(voucher, lines, audit);
    }
}
