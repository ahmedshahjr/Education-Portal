using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;

/// <summary>A fee invoice as the PDF shows it: the number, the period, the lines and the totals (EDP-41).</summary>
public sealed record FeeInvoicePdfModel(
    string SchoolName,
    string Number,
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
    IReadOnlyList<FeeInvoicePdfLine> Lines);

/// <summary>One fee head line of the invoice.</summary>
public sealed record FeeInvoicePdfLine(string FeeHeadName, decimal Amount, decimal Discount, decimal Net);

/// <summary>
/// The PDF of one fee invoice (EDP-41). It needs the Fees module with the View right, and the invoice's campus must be one the
/// user may see; another campus is refused with 403, another school's invoice is not found.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeInvoicePdfQuery
{
    public Guid InvoiceId { get; init; }
}

public class GetFeeInvoicePdfQueryValidator : AbstractValidator<GetFeeInvoicePdfQuery>
{
    public GetFeeInvoicePdfQueryValidator()
    {
        RuleFor(q => q.InvoiceId).NotEqual(Guid.Empty);
    }
}

public class GetFeeInvoicePdfQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IFeeInvoicePdfRenderer _renderer;

    public GetFeeInvoicePdfQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IFeeInvoicePdfRenderer renderer)
    {
        _context = context;
        _campusAccess = campusAccess;
        _renderer = renderer;
    }

    /// <summary>Returns the invoice PDF and its file name. The PDF holds a student's fee data, so it is not logged.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetFeeInvoicePdfQuery request, CancellationToken cancellationToken)
    {
        var id = await _context.FeeInvoices.ResolveIdAsync(request.InvoiceId, cancellationToken);
        var invoice = await _context.FeeInvoices.AsNoTracking().SingleAsync(i => i.Id == id, cancellationToken);
        await _campusAccess.EnsureCampusAsync(invoice.CampusId, ModuleCode.Fees, AccessRight.View, cancellationToken);

        var schoolName = await _context.Schools.AsNoTracking().Where(s => s.Id == invoice.SchoolId).Select(s => s.Name).SingleAsync(cancellationToken);
        var invoiceLines = await _context.FeeInvoiceLines.AsNoTracking().Where(l => l.InvoiceId == id).ToListAsync(cancellationToken);
        var headIds = invoiceLines.Select(l => l.FeeHeadId).Distinct().ToList();
        var headNames = await _context.FeeHeads.AsNoTracking()
            .Where(h => headIds.Contains(h.Id))
            .ToDictionaryAsync(h => h.Id, h => h.Name, cancellationToken);
        var lines = invoiceLines
            .OrderBy(l => headNames[l.FeeHeadId], StringComparer.Ordinal)
            .Select(l => new FeeInvoicePdfLine(headNames[l.FeeHeadId], l.Amount, l.Discount, l.Net))
            .ToList();

        var model = new FeeInvoicePdfModel(
            schoolName,
            invoice.Number,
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
            lines);

        return (_renderer.Render(model), $"{invoice.Number}.pdf");
    }
}
