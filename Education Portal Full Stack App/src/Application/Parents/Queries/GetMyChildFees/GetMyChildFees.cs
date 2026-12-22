using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Queries.GetMyChildFees;

/// <summary>One linked child's fee invoices (not voided, newest first) and counter receipts (EDP-66).</summary>
public sealed record MyChildFeesDto(IReadOnlyList<FeeInvoiceDto> Invoices, IReadOnlyList<FeeReceiptDto> Receipts);

/// <summary>
/// One linked child's fee invoices and receipts, for the signed-in parent (EDP-66). The parent must be linked to the child with
/// financial notices switched on; any other child is refused with 403. Read only and it cannot change anything. Needs the Fees
/// module and the View right. The link is the scope, so no campus check: a parent holds no campus rows.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetMyChildFeesQuery
{
    public Guid StudentId { get; init; }
}

public class GetMyChildFeesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildFeesQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<MyChildFeesDto> Handle(GetMyChildFeesQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireFinancialLinkAsync(_context, parentId, studentId, cancellationToken);

        var invoices = await (
            from i in _context.FeeInvoices.AsNoTracking()
            join p in _context.UserDetails.AsNoTracking() on i.StudentUserDetailsId equals p.Id
            join c in _context.Campuses.AsNoTracking() on i.CampusId equals c.Id
            where i.StudentUserDetailsId == studentId && i.Status != FeeInvoiceStatus.Voided
            orderby i.Created descending
            select new FeeInvoiceDto(
                i.PublicId,
                i.Number,
                p.PublicId,
                c.PublicId,
                i.AcademicYear,
                i.BillingPeriod,
                i.DueDate,
                i.Gross,
                i.Discount,
                i.Net,
                i.LateFine,
                i.Paid,
                i.Balance,
                i.Status))
            .ToListAsync(cancellationToken);

        var receipts = await (
            from r in _context.FeeReceipts.AsNoTracking()
            join i in _context.FeeInvoices.AsNoTracking() on r.FeeInvoiceId equals i.Id
            join c in _context.Campuses.AsNoTracking() on r.CampusId equals c.Id
            where i.StudentUserDetailsId == studentId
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
                _context.FeeReceiptReversals.Any(v => v.FeeReceiptId == r.Id)))
            .ToListAsync(cancellationToken);

        return new MyChildFeesDto(invoices, receipts);
    }
}
