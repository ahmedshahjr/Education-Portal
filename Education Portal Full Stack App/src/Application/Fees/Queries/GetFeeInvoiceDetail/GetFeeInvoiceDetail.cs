using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeInvoiceDetail;

/// <summary>One fee head line of an invoice, with its late fine.</summary>
public sealed record FeeInvoiceDetailLine(string FeeHeadName, decimal Amount, decimal Discount, decimal Net, decimal LateFine, decimal TaxRate, decimal Tax);

/// <summary>A payment received against an invoice.</summary>
public sealed record FeeInvoiceDetailReceipt(
    Guid Id,
    string Number,
    decimal Amount,
    PaymentMethod Method,
    DateOnly ReceivedOn,
    string? Reference,
    string CollectedBy);

/// <summary>One installment of a split invoice (EDP-41).</summary>
public sealed record FeeInvoiceDetailInstallment(int Sequence, decimal Amount, DateOnly DueDate);

/// <summary>The invoice header, its lines and the receipts against it (EDP-41).</summary>
public sealed record FeeInvoiceDetailDto(
    Guid Id,
    string Number,
    string StudentName,
    string AcademicYear,
    string BillingPeriod,
    DateOnly DueDate,
    decimal Gross,
    decimal Discount,
    decimal Net,
    decimal LateFine,
    decimal Paid,
    decimal Balance,
    FeeInvoiceStatus Status,
    IReadOnlyList<FeeInvoiceDetailLine> Lines,
    IReadOnlyList<FeeInvoiceDetailReceipt> Receipts,
    decimal Tax,
    decimal TaxRate,
    decimal PreviousArrears,
    string? CountryPackCode,
    int? CountryPackVersion,
    IReadOnlyList<FeeInvoiceDetailInstallment> Installments,
    string? LateFineWaivedReason,
    IReadOnlyList<FeeInvoiceDetailLateFine> LateFineLog,
    int CurrencyDecimals);

/// <summary>One change of the invoice's late fine.</summary>
public sealed record FeeInvoiceDetailLateFine(DateTimeOffset ChangedAt, decimal From, decimal To);

/// <summary>
/// The detail of one fee invoice (EDP-41). It needs the Fees module with the View right, and the invoice's campus must be one the
/// user may see; another campus is refused with 403, another school's invoice is not found.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeInvoiceDetailQuery
{
    public Guid InvoiceId { get; init; }
}

public class GetFeeInvoiceDetailQueryValidator : AbstractValidator<GetFeeInvoiceDetailQuery>
{
    public GetFeeInvoiceDetailQueryValidator()
    {
        RuleFor(q => q.InvoiceId).NotEqual(Guid.Empty);
    }
}

public class GetFeeInvoiceDetailQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    private readonly IIdentityService _identity;

    public GetFeeInvoiceDetailQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identity)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identity = identity;
    }

    public async Task<FeeInvoiceDetailDto> Handle(GetFeeInvoiceDetailQuery request, CancellationToken cancellationToken)
    {
        var id = await _context.FeeInvoices.ResolveIdAsync(request.InvoiceId, cancellationToken);
        var invoice = await _context.FeeInvoices.AsNoTracking().SingleAsync(i => i.Id == id, cancellationToken);
        await _campusAccess.EnsureCampusAsync(invoice.CampusId, ModuleCode.Fees, AccessRight.View, cancellationToken);

        var studentName = await _context.UserDetails.AsNoTracking()
            .Where(p => p.Id == invoice.StudentUserDetailsId)
            .Select(p => p.FirstName + " " + p.LastName)
            .SingleAsync(cancellationToken);

        var lines = await (
            from l in _context.FeeInvoiceLines.AsNoTracking()
            join h in _context.FeeHeads.AsNoTracking() on l.FeeHeadId equals h.Id
            where l.InvoiceId == id
            orderby h.Name
            select new FeeInvoiceDetailLine(h.Name, l.Amount, l.Discount, l.Net, l.LateFine, l.TaxRate, l.Tax))
            .ToListAsync(cancellationToken);

        var receipts = await _context.FeeReceipts.AsNoTracking()
            .Where(r => r.FeeInvoiceId == id)
            .OrderBy(r => r.ReceivedOn).ThenBy(r => r.Number)
            .Select(r => new FeeInvoiceDetailReceipt(r.PublicId, r.Number, r.Amount, r.Method, r.ReceivedOn, r.Reference, r.CollectedBy))
            .ToListAsync(cancellationToken);
        var names = await AccountNames.ResolveAsync(_identity, receipts.Select(r => r.CollectedBy));
        receipts = receipts.Select(r => r with { CollectedBy = names[r.CollectedBy] }).ToList();

        var installments = await _context.FeeInstallments.AsNoTracking()
            .Where(i => i.InvoiceId == id)
            .OrderBy(i => i.Sequence)
            .Select(i => new FeeInvoiceDetailInstallment(i.Sequence, i.Amount, i.DueDate))
            .ToListAsync(cancellationToken);

        return new FeeInvoiceDetailDto(
            invoice.PublicId,
            invoice.Number,
            studentName,
            invoice.AcademicYear,
            invoice.BillingPeriod,
            invoice.DueDate,
            invoice.Gross,
            invoice.Discount,
            invoice.Net,
            invoice.LateFine,
            invoice.Paid,
            invoice.Balance,
            invoice.Status,
            lines,
            receipts,
            invoice.Tax,
            invoice.TaxRateSnapshot,
            invoice.PreviousArrears,
            invoice.CountryPackCode,
            invoice.CountryPackVersion,
            installments,
            invoice.LateFineWaivedReason,
            await LateFineLog.ReadAsync(_context, invoice.PublicId, cancellationToken),
            (await SchoolCurrency.FindAsync(_context, invoice.SchoolId, cancellationToken)).CurrencyDecimals);
    }
}
