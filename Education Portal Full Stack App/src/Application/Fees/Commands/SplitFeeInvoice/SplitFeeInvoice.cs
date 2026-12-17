using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.SplitFeeInvoice;

/// <summary>
/// Splits an issued invoice into 2 to 6 installments (EDP-41). The first installment takes the remainder, so the parts add up to
/// the net amount exactly. Each installment falls due one month after the last. An invoice is split once. Needs the Fees module
/// with the Edit right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Edit)]
public record SplitFeeInvoiceCommand
{
    public Guid InvoiceId { get; init; }

    public int Count { get; init; }
}

public class SplitFeeInvoiceCommandValidator : AbstractValidator<SplitFeeInvoiceCommand>
{
    public SplitFeeInvoiceCommandValidator()
    {
        RuleFor(c => c.InvoiceId).NotEqual(Guid.Empty);
        RuleFor(c => c.Count).InclusiveBetween(FeeInstallment.MinCount, FeeInstallment.MaxCount);
    }
}

public class SplitFeeInvoiceCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;

    public SplitFeeInvoiceCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
    }

    public async Task Handle(SplitFeeInvoiceCommand request, CancellationToken cancellationToken)
    {
        var id = await _context.FeeInvoices.ResolveIdAsync(request.InvoiceId, cancellationToken);
        var invoice = await _context.FeeInvoices.SingleAsync(i => i.Id == id, cancellationToken);
        await _campusAccess.EnsureCampusAsync(invoice.CampusId, ModuleCode.Fees, AccessRight.Edit, cancellationToken);

        if (invoice.Status != FeeInvoiceStatus.Issued)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.InvoiceId), ValidationMessages.FeeInvoiceNotSplittable)]);
        }

        var already = await _context.FeeInstallments.AnyAsync(f => f.InvoiceId == id, cancellationToken);
        if (already)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.InvoiceId), ValidationMessages.FeeInvoiceNotSplittable)]);
        }

        var currency = await SchoolCurrency.LoadAsync(_context, _tenant.SchoolId, cancellationToken);
        var parts = FeeInstallment.Split(invoice.Net, request.Count, currency.CurrencyDecimals);
        for (var i = 0; i < parts.Length; i++)
        {
            var due = invoice.DueDate.AddMonths(i);
            _context.FeeInstallments.Add(FeeInstallment.Create(_tenant.SchoolId, id, i + 1, parts[i], due));
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
