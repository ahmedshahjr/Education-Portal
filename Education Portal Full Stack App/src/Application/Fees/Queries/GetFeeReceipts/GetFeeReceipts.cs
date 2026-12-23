using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeReceipts;

/// <summary>
/// The counter receipts of the campuses the user may see, newest first (EDP-42). Filter by campus. Needs the Fees module with
/// the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeReceiptsQuery
{
    public Guid? CampusId { get; init; }
}

public class GetFeeReceiptsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetFeeReceiptsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<FeeReceiptDto>> Handle(GetFeeReceiptsQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken);

        var query = _context.FeeReceipts.AsNoTracking().AsQueryable();
        if (allowed is not null)
        {
            query = query.Where(r => allowed.Contains(r.CampusId));
        }

        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            query = query.Where(r => r.CampusId == campusId);
        }

        return await (
            from r in query
            join i in _context.FeeInvoices.AsNoTracking() on r.FeeInvoiceId equals i.Id
            join c in _context.Campuses.AsNoTracking() on r.CampusId equals c.Id
            join p in _context.UserDetails.AsNoTracking() on i.StudentUserDetailsId equals p.Id
            orderby r.Created descending
            select new FeeReceiptDto(
                r.PublicId,
                r.Number,
                i.PublicId,
                i.Number,
                c.PublicId,
                r.Amount,
                r.Method,
                r.ReceivedOn,
                r.Reference,
                _context.FeeReceiptReversals.Any(v => v.FeeReceiptId == r.Id),
                p.FirstName + " " + p.LastName,
                r.CollectedBy))
            .ToListAsync(cancellationToken);
    }
}
