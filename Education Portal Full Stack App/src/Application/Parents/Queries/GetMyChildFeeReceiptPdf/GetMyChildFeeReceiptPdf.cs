using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Queries.GetMyChildFeeReceiptPdf;

/// <summary>
/// The PDF of one counter receipt of a linked child, for the signed-in parent (EDP-66). The receipt's invoice must belong to a
/// child the parent is linked to with financial notices on (403 otherwise); a receipt of a voided invoice, or of another school,
/// is not found. Needs the Fees module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetMyChildFeeReceiptPdfQuery
{
    public Guid ReceiptId { get; init; }
}

public class GetMyChildFeeReceiptPdfQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly IFeeReceiptPdfRenderer _renderer;

    public GetMyChildFeeReceiptPdfQueryHandler(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        IFeeReceiptPdfRenderer renderer)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
        _renderer = renderer;
    }

    /// <summary>Returns the receipt PDF and its file name. The PDF holds a student's payment data, so it is not logged.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetMyChildFeeReceiptPdfQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var id = await _context.FeeReceipts.ResolveIdAsync(request.ReceiptId, cancellationToken);
        var receipt = await _context.FeeReceipts.AsNoTracking()
            .SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException(request.ReceiptId.ToString(), nameof(FeeReceipt));
        var invoice = await _context.FeeInvoices.AsNoTracking()
            .SingleOrDefaultAsync(i => i.Id == receipt.FeeInvoiceId && i.Status != FeeInvoiceStatus.Voided, cancellationToken)
            ?? throw new NotFoundException(request.ReceiptId.ToString(), nameof(FeeReceipt));
        await ParentChildren.RequireFinancialLinkAsync(_context, parentId, invoice.StudentUserDetailsId, cancellationToken);

        var schoolName = await _context.Schools.AsNoTracking()
            .Where(s => s.Id == invoice.SchoolId)
            .Select(s => s.Name)
            .SingleAsync(cancellationToken);
        var currency = await SchoolCurrency.LoadAsync(_context, invoice.SchoolId, cancellationToken);
        var reversed = await _context.FeeReceiptReversals.AnyAsync(v => v.FeeReceiptId == receipt.Id, cancellationToken);

        var model = new FeeReceiptPdfModel(
            schoolName,
            receipt.Number,
            invoice.Number,
            currency.CurrencyCode,
            receipt.Amount,
            receipt.Method,
            receipt.ReceivedOn,
            receipt.Reference,
            reversed);

        return (_renderer.Render(model), $"{receipt.Number}.pdf");
    }
}
