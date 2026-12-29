using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Queries.GetMyChildFeeInvoice;

/// <summary>One line of a fee invoice: the fee head and its amounts as billed (EDP-66).</summary>
public sealed record FeeInvoiceLineDto(string Code, string Name, decimal Amount, decimal Discount, decimal Net, decimal Tax);

/// <summary>An invoice with its lines and the payments (allocations) made against it (EDP-66).</summary>
public sealed record MyChildFeeInvoiceDto(
    FeeInvoiceDto Invoice,
    IReadOnlyList<FeeInvoiceLineDto> Lines,
    IReadOnlyList<FeeReceiptDto> Payments);

/// <summary>
/// One invoice of a linked child, read only, for the parent (EDP-66). The parent must be linked to the child with financial notices
/// on (403 otherwise). The invoice must belong to that child and not be voided, so another child's invoice is not found. Needs the
/// Fees module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetMyChildFeeInvoiceQuery
{
    public Guid StudentId { get; init; }

    public Guid InvoiceId { get; init; }
}

public class GetMyChildFeeInvoiceQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildFeeInvoiceQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<MyChildFeeInvoiceDto> Handle(GetMyChildFeeInvoiceQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.AsNoTracking().ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireFinancialLinkAsync(_context, parentId, studentId, cancellationToken);

        var invoiceId = await _context.FeeInvoices.AsNoTracking().ResolveIdAsync(request.InvoiceId, cancellationToken);
        var invoices = _context.FeeInvoices.AsNoTracking()
            .Where(i => i.Id == invoiceId && i.StudentUserDetailsId == studentId && i.Status != FeeInvoiceStatus.Voided);

        var invoice = await ParentFeeProjections.Invoices(invoices, _context).SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(request.InvoiceId.ToString(), nameof(FeeInvoice));

        var lines = await (
            from l in _context.FeeInvoiceLines.AsNoTracking()
            join h in _context.FeeHeads.AsNoTracking() on l.FeeHeadId equals h.Id
            where l.InvoiceId == invoiceId
            orderby h.Code
            select new FeeInvoiceLineDto(h.Code, h.Name, l.Amount, l.Discount, l.Net, l.Tax))
            .ToListAsync(cancellationToken);

        var payments = await ParentFeeProjections.Receipts(invoices, _context).ToListAsync(cancellationToken);

        return new MyChildFeeInvoiceDto(invoice, lines, payments);
    }
}
