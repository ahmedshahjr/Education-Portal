using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.ReverseFeeReceipt;

/// <summary>
/// Reverses a counter receipt (EDP-42). An approver other than the collector writes the reason; the invoice gets its balance
/// back. A receipt is reversed once. Needs the Fees module with the Approve right on the receipt's campus, and an open
/// FeesCollection period.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Approve)]
public record ReverseFeeReceiptCommand
{
    /// <summary>The receipt's public id. The route names it; an id in the body is ignored.</summary>
    public Guid ReceiptId { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class ReverseFeeReceiptCommandValidator : AbstractValidator<ReverseFeeReceiptCommand>
{
    public ReverseFeeReceiptCommandValidator()
    {
        RuleFor(c => c.ReceiptId).NotEqual(Guid.Empty);
        RuleFor(c => c.Reason.Trim()).NotEmpty().MaximumLength(FeeReceiptReversal.ReasonMaxLength);
    }
}

public class ReverseFeeReceiptCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public ReverseFeeReceiptCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(ReverseFeeReceiptCommand request, CancellationToken cancellationToken)
    {
        var receiptId = await _context.FeeReceipts.ResolveIdAsync(request.ReceiptId, cancellationToken);
        var receipt = await _context.FeeReceipts.SingleAsync(r => r.Id == receiptId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(receipt.CampusId, ModuleCode.Fees, AccessRight.Approve, cancellationToken);

        var approver = _user.Id ?? throw new ForbiddenAccessException();
        if (string.Equals(approver, receipt.CollectedBy, StringComparison.Ordinal))
        {
            throw new ForbiddenAccessException();
        }

        await DataLockRules.EnsureOpenAsync(_context, _clock, receipt.CampusId, DataLockSection.FeesCollection, DataLockRules.Today(_clock), cancellationToken);

        var alreadyReversed = await _context.FeeReceiptReversals.AnyAsync(r => r.FeeReceiptId == receipt.Id, cancellationToken);
        if (alreadyReversed)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.ReceiptId), ValidationMessages.FeeReceiptAlreadyReversed)]);
        }

        var invoice = await _context.FeeInvoices.SingleAsync(i => i.Id == receipt.FeeInvoiceId, cancellationToken);
        invoice.ReverseReceipt(receipt.Amount);
        _context.FeeReceiptReversals.Add(FeeReceiptReversal.Create(
            receipt.SchoolId,
            receipt.CampusId,
            receipt.Id,
            invoice.Id,
            receipt.Amount,
            request.Reason,
            approver));

        await _context.SaveChangesAsync(cancellationToken);
    }
}
