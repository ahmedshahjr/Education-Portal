using EducationPortal.Application.Accounting.Commands.PostFeePostings;
using EducationPortal.Application.Accounting.Common;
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

namespace EducationPortal.Application.Fees.Commands.VoidFeeInvoice;

/// <summary>
/// Voids a fee invoice (EDP-41). The invoice is kept, never deleted, and its balance goes to zero with the reason. An
/// invoice with payments is refused until they are reversed. If its receivable was already posted to the ledger, a reversing
/// journal entry is posted in the same save so the ledger stays balanced; if it was not yet posted, the posting is closed so
/// the job never posts a voided invoice. Needs the Fees module with the Approve right on the invoice's campus and an open
/// FeesBilling period. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Approve)]
public record VoidFeeInvoiceCommand
{
    /// <summary>The invoice's public id. The route names it; an id in the body is ignored.</summary>
    public Guid InvoiceId { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class VoidFeeInvoiceCommandValidator : AbstractValidator<VoidFeeInvoiceCommand>
{
    public VoidFeeInvoiceCommandValidator()
    {
        RuleFor(c => c.InvoiceId).NotEqual(Guid.Empty);
        RuleFor(c => c.Reason.Trim()).NotEmpty().MaximumLength(FeeInvoice.VoidReasonMaxLength);
    }
}

public class VoidFeeInvoiceCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _clock;

    public VoidFeeInvoiceCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _clock = clock;
    }

    public async Task Handle(VoidFeeInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoiceId = await _context.FeeInvoices.ResolveIdAsync(request.InvoiceId, cancellationToken);
        var invoice = await _context.FeeInvoices.SingleAsync(i => i.Id == invoiceId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(invoice.CampusId, ModuleCode.Fees, AccessRight.Approve, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, invoice.CampusId, DataLockSection.FeesBilling, DataLockRules.Today(_clock), cancellationToken);

        if (invoice.Status == FeeInvoiceStatus.Voided)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.InvoiceId), ValidationMessages.FeeInvoiceAlreadyVoided)]);
        }

        if (invoice.Paid != 0m)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.InvoiceId), ValidationMessages.FeeInvoiceHasPayments)]);
        }

        invoice.Void(request.Reason.Trim());

        var posting = await _context.FeePostings.SingleOrDefaultAsync(p => p.FeeInvoiceId == invoice.Id, cancellationToken);
        if (posting is not null)
        {
            if (posting.Status == FeePostingStatus.Posted && posting.Amount != 0m)
            {
                await PostReversalAsync(invoice, posting.Amount, posting.TaxAmount, cancellationToken);
            }

            // Closed so the posting job never books a voided invoice. A posted one keeps its entry and the reversal above.
            posting.MarkPosted(null);
        }

        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.FeeInvoiceVoided,
            SecurityAuditOutcome.Success,
            targetType: nameof(FeeInvoice),
            targetId: invoice.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private async Task PostReversalAsync(FeeInvoice invoice, decimal amount, decimal tax, CancellationToken cancellationToken)
    {
        var creditCode = FeeCreditAccount.CodeFor(invoice);
        var accounts = await _context.LedgerAccounts
            .Where(a => a.SchoolId == invoice.SchoolId
                && (a.Code == PostFeePostingsCommandHandler.ReceivableCode || a.Code == creditCode || a.Code == PostFeePostingsCommandHandler.TaxPayableCode))
            .Select(a => new { a.Code, a.Id })
            .ToListAsync(cancellationToken);
        var receivableId = accounts.SingleOrDefault(a => a.Code == PostFeePostingsCommandHandler.ReceivableCode)?.Id
            ?? throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(VoidFeeInvoiceCommand.InvoiceId), ValidationMessages.FeeInvoiceAccountsMissing)]);
        var incomeId = accounts.SingleOrDefault(a => a.Code == creditCode)?.Id
            ?? throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(VoidFeeInvoiceCommand.InvoiceId), ValidationMessages.FeeInvoiceAccountsMissing)]);

        var taxPayableId = accounts.SingleOrDefault(a => a.Code == PostFeePostingsCommandHandler.TaxPayableCode)?.Id;
        if (tax != 0m && taxPayableId is null)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(VoidFeeInvoiceCommand.InvoiceId), ValidationMessages.FeeInvoiceAccountsMissing)]);
        }

        var today = DataLockRules.Today(_clock);
        var number = await JournalRules.NextNumberAsync(_context, invoice.SchoolId, VoucherType.Journal, today.Year, cancellationToken);
        var entry = JournalEntry.Post(
            invoice.SchoolId,
            invoice.CampusId,
            VoucherType.Journal,
            number,
            today,
            $"Void of fee invoice {invoice.Number}",
            JournalSource.Fees,
            FeeReceivableLines.Reverse(FeeReceivableLines.Issue(receivableId, incomeId, taxPayableId, amount, tax)));

        _context.JournalEntries.Add(entry);
    }
}
