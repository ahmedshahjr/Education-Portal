using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeReceiptPdf;

/// <summary>
/// The PDF of one counter receipt for staff (EDP-42). It needs the Fees module with the View right, and the receipt's campus must
/// be one the user may see; another campus is refused with 403, another school's receipt is not found.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeReceiptPdfQuery
{
    public Guid ReceiptId { get; init; }
}

public class GetFeeReceiptPdfQueryValidator : AbstractValidator<GetFeeReceiptPdfQuery>
{
    public GetFeeReceiptPdfQueryValidator()
    {
        RuleFor(q => q.ReceiptId).NotEqual(Guid.Empty);
    }
}

public class GetFeeReceiptPdfQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IFeeReceiptPdfRenderer _renderer;

    public GetFeeReceiptPdfQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IFeeReceiptPdfRenderer renderer)
    {
        _context = context;
        _campusAccess = campusAccess;
        _renderer = renderer;
    }

    /// <summary>Returns the receipt PDF and its file name. The PDF holds a student's payment data, so it is not logged.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetFeeReceiptPdfQuery request, CancellationToken cancellationToken)
    {
        var id = await _context.FeeReceipts.ResolveIdAsync(request.ReceiptId, cancellationToken);
        var receipt = await _context.FeeReceipts.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException(request.ReceiptId.ToString(), nameof(FeeReceipt));
        await _campusAccess.EnsureCampusAsync(receipt.CampusId, ModuleCode.Fees, AccessRight.View, cancellationToken);

        var invoice = await _context.FeeInvoices.AsNoTracking().SingleAsync(i => i.Id == receipt.FeeInvoiceId, cancellationToken);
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
