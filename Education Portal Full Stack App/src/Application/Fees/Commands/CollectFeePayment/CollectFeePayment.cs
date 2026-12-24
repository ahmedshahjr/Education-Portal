using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.CollectFeePayment;

/// <summary>
/// Takes a counter payment against a fee invoice (EDP-42). The amount can not exceed the balance, and a repeated submit with
/// the same idempotency key returns the receipt already written, without taking the money twice. Needs the Fees module with
/// the Create right on the invoice's campus, and an open FeesCollection period.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Create)]
public record CollectFeePaymentCommand
{
    /// <summary>The invoice's public id.</summary>
    public Guid InvoiceId { get; init; }

    public decimal Amount { get; init; }

    public PaymentMethod Method { get; init; }

    /// <summary>The day the money was received, not the day it was typed in.</summary>
    public DateOnly ReceivedOn { get; init; }

    /// <summary>A cheque number, transfer reference or wallet transaction id, when the method has one.</summary>
    public string? Reference { get; init; }

    /// <summary>Chosen by the client once per payment attempt, so a retry after a lost response is safe.</summary>
    public Guid IdempotencyKey { get; init; }
}

public record CollectFeePaymentResult(Guid ReceiptId, string Number);

public class CollectFeePaymentCommandValidator : AbstractValidator<CollectFeePaymentCommand>
{
    public CollectFeePaymentCommandValidator()
    {
        RuleFor(c => c.InvoiceId).NotEqual(Guid.Empty);
        RuleFor(c => c.Amount).GreaterThan(0m);
        RuleFor(c => c.Amount).Must(a => decimal.Round(a, 2) == a).WithMessage(_ => ValidationMessages.FeeAmountTwoDecimals);
        RuleFor(c => c.Method).IsInEnum();
        RuleFor(c => c.ReceivedOn).NotEqual(default(DateOnly));
        RuleFor(c => c.Reference).MaximumLength(FeeReceipt.ReferenceMaxLength);
        RuleFor(c => c.IdempotencyKey).NotEqual(Guid.Empty);
    }
}

public class CollectFeePaymentCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IUser _user;
    private readonly TimeProvider _clock;
    private readonly IIdentityService _identityService;
    private readonly IReceiptNumberSequence _receiptNumbers;

    public CollectFeePaymentCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, IUser user, TimeProvider clock, IIdentityService identityService, IReceiptNumberSequence receiptNumbers)
    {
        _context = context;
        _receiptNumbers = receiptNumbers;
        _campusAccess = campusAccess;
        _user = user;
        _clock = clock;
        _identityService = identityService;
    }

    public async Task<CollectFeePaymentResult> Handle(CollectFeePaymentCommand request, CancellationToken cancellationToken)
    {
        var replay = await _context.FeeReceipts
            .Where(r => r.IdempotencyKey == request.IdempotencyKey)
            .Select(r => new { r.CampusId, r.PublicId, r.Number })
            .FirstOrDefaultAsync(cancellationToken);
        if (replay is not null)
        {
            await _campusAccess.EnsureCampusAsync(replay.CampusId, ModuleCode.Fees, AccessRight.Create, cancellationToken);
            return new CollectFeePaymentResult(replay.PublicId, replay.Number);
        }

        var invoiceId = await _context.FeeInvoices.ResolveIdAsync(request.InvoiceId, cancellationToken);
        var invoice = await _context.FeeInvoices.SingleAsync(i => i.Id == invoiceId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(invoice.CampusId, ModuleCode.Fees, AccessRight.Create, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, invoice.CampusId, DataLockSection.FeesCollection, DataLockRules.Today(_clock), cancellationToken);

        if (invoice.Status == FeeInvoiceStatus.Voided)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.InvoiceId), ValidationMessages.FeeInvoiceNotPayable)]);
        }

        if (request.Amount > invoice.Balance)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Amount), ValidationMessages.FeePaymentExceedsBalance)]);
        }

        var collectedBy = _user.Id ?? throw new ForbiddenAccessException();
        var number = await _receiptNumbers.NextAsync(invoice.SchoolId, invoice.CampusId, request.ReceivedOn, cancellationToken);
        var receipt = FeeReceipt.Create(
            invoice.SchoolId,
            invoice.CampusId,
            invoice.Id,
            number,
            request.Amount,
            request.Method,
            request.ReceivedOn,
            request.Reference,
            request.IdempotencyKey,
            collectedBy);

        invoice.ApplyPayment(request.Amount);
        _context.FeeReceipts.Add(receipt);
        // The ledger outbox row is saved with the receipt, so a payment is posted to the ledger exactly once (EDP-42).
        _context.FeeReceiptPostings.Add(FeeReceiptPosting.Queue(receipt));
        await QueueReceiptNoticesAsync(invoice.SchoolId, invoice.StudentUserDetailsId, receipt.Number, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new CollectFeePaymentResult(receipt.PublicId, receipt.Number);
    }

    /// <summary>Tells each guardian with financial notices on that a payment was received for their child (EDP-13).</summary>
    private async Task QueueReceiptNoticesAsync(int schoolId, int studentUserDetailsId, string receiptNumber, CancellationToken cancellationToken)
    {
        var links = await GuardianMessages.GuardianLinksAsync(_context, schoolId, [studentUserDetailsId], GuardianMessages.Notice.Financial, cancellationToken);
        if (links.Count == 0)
        {
            return;
        }

        var language = await GuardianNoticeMessage.SchoolLanguageAsync(_context, schoolId, cancellationToken);
        var (subject, body) = GuardianNoticeMessage.FeeReceipt(language, receiptNumber);
        var now = _clock.GetUtcNow();
        foreach (var link in links)
        {
            await GuardianMessages.QueueForGuardianAsync(
                _context, _identityService, schoolId, link.GuardianUserDetailsId, subject, body, $"fee-receipt:{receiptNumber}:{link.GuardianUserDetailsId}", now, cancellationToken);
        }
    }

    /// <summary>
    /// A receipt number that is unique within the school. It is random rather than sequential for now, like invoice numbers;
    /// a per-campus sequence is a follow-up.
    /// </summary>
}
