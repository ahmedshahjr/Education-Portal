using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Queries.GetMyChildFeeInvoicePdf;

/// <summary>
/// The PDF of one linked child's fee invoice, for the signed-in parent (EDP-66). The invoice's student must be linked to the parent
/// with financial notices on; another child's invoice is refused with 403, and a voided invoice is not found. Needs the Fees module
/// with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetMyChildFeeInvoicePdfQuery
{
    public Guid InvoiceId { get; init; }
}

public class GetMyChildFeeInvoicePdfQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly IFeeInvoicePdfRenderer _renderer;

    public GetMyChildFeeInvoicePdfQueryHandler(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        IFeeInvoicePdfRenderer renderer)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
        _renderer = renderer;
    }

    /// <summary>Returns the invoice PDF and its file name. The PDF holds a student's fee data, so it is not logged.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetMyChildFeeInvoicePdfQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var id = await _context.FeeInvoices.ResolveIdAsync(request.InvoiceId, cancellationToken);
        var invoice = await _context.FeeInvoices.AsNoTracking()
            .SingleOrDefaultAsync(i => i.Id == id && i.Status != FeeInvoiceStatus.Voided, cancellationToken)
            ?? throw new NotFoundException(request.InvoiceId.ToString(), nameof(FeeInvoice));
        await ParentChildren.RequireFinancialLinkAsync(_context, parentId, invoice.StudentUserDetailsId, cancellationToken);

        var model = await FeeInvoicePdfModelBuilder.BuildAsync(_context, invoice, cancellationToken);

        return (_renderer.Render(model), $"{invoice.Number}.pdf");
    }
}
