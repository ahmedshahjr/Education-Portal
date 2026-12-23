using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Queries.GetMyChildFeeReceipt;

/// <summary>
/// One counter receipt of a linked child, read only, for the parent (EDP-66). The parent must be linked to the child with financial
/// notices on (403 otherwise). The receipt must belong to that child's non-voided invoice, so another child's receipt is not found.
/// Needs the Fees module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetMyChildFeeReceiptQuery
{
    public Guid StudentId { get; init; }

    public Guid ReceiptId { get; init; }
}

public class GetMyChildFeeReceiptQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildFeeReceiptQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<FeeReceiptDto> Handle(GetMyChildFeeReceiptQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.AsNoTracking().ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireFinancialLinkAsync(_context, parentId, studentId, cancellationToken);

        var invoices = _context.FeeInvoices.AsNoTracking()
            .Where(i => i.StudentUserDetailsId == studentId && i.Status != FeeInvoiceStatus.Voided);

        return await ParentFeeProjections.Receipts(invoices, _context, request.ReceiptId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(request.ReceiptId.ToString(), nameof(FeeReceipt));
    }
}
