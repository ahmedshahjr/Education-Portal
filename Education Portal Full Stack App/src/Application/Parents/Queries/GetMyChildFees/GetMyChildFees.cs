using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Queries.GetMyChildFees;

/// <summary>
/// One linked child's fees (EDP-66): the invoices (not voided, newest first), the counter receipts, and the balance summary in the
/// campus currency. <see cref="TotalDue"/> is the balance of every open invoice, <see cref="Overdue"/> the balance of overdue ones,
/// and <see cref="PaidThisYear"/> the receipts not reversed this calendar year (UTC).
/// </summary>
public sealed record MyChildFeesDto(
    string CurrencyCode,
    decimal TotalDue,
    decimal Overdue,
    decimal PaidThisYear,
    IReadOnlyList<FeeInvoiceDto> Invoices,
    IReadOnlyList<FeeReceiptDto> Receipts);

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
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public GetMyChildFeesQueryHandler(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        ICurrentTenant tenant,
        TimeProvider clock)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<MyChildFeesDto> Handle(GetMyChildFeesQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireFinancialLinkAsync(_context, parentId, studentId, cancellationToken);

        var currency = await SchoolCurrency.LoadAsync(_context, _tenant.SchoolId, cancellationToken);
        var studentInvoices = _context.FeeInvoices.AsNoTracking()
            .Where(i => i.StudentUserDetailsId == studentId);

        var invoices = await ParentFeeProjections.Invoices(
                studentInvoices.Where(i => i.Status != FeeInvoiceStatus.Voided), _context)
            .ToListAsync(cancellationToken);

        var receipts = await ParentFeeProjections.Receipts(studentInvoices, _context)
            .ToListAsync(cancellationToken);

        var year = DataLockRules.Today(_clock).Year;
        var totalDue = invoices.Where(i => i.Status != FeeInvoiceStatus.Paid).Sum(i => i.Balance);
        var overdue = invoices.Where(i => i.Status == FeeInvoiceStatus.Overdue).Sum(i => i.Balance);
        var paidThisYear = receipts.Where(r => !r.Reversed && r.ReceivedOn.Year == year).Sum(r => r.Amount);

        return new MyChildFeesDto(currency.CurrencyCode, totalDue, overdue, paidThisYear, invoices, receipts);
    }
}
