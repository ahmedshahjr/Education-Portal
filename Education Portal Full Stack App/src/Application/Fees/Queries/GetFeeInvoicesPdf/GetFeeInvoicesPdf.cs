using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeInvoicesPdf;

/// <summary>
/// One PDF holding every fee invoice of a campus for a billing period, one page each, voided invoices left out (EDP-41). It needs
/// the Fees module with the View right on that campus. A campus the user may not see is refused with 403.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeInvoicesPdfQuery
{
    public Guid CampusId { get; init; }

    /// <summary>The billing period, YYYY-MM.</summary>
    public string BillingPeriod { get; init; } = string.Empty;

    /// <summary>Only the invoices of this grade. Left out prints every grade.</summary>
    public ClassLevel? Level { get; init; }

    /// <summary>Only the invoices of this section, such as "A". Blank prints every section.</summary>
    public string? Section { get; init; }
}

public class GetFeeInvoicesPdfQueryValidator : AbstractValidator<GetFeeInvoicesPdfQuery>
{
    public GetFeeInvoicesPdfQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty);
        RuleFor(q => q.Level).IsInEnum();
        RuleFor(q => q.Section).MaximumLength(Section.NameMaxLength);
        RuleFor(q => q.BillingPeriod).Matches(@"^\d{4}-(0[1-9]|1[0-2])$");
    }
}

public class GetFeeInvoicesPdfQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IFeeInvoicePdfRenderer _renderer;

    public GetFeeInvoicesPdfQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IFeeInvoicePdfRenderer renderer)
    {
        _context = context;
        _campusAccess = campusAccess;
        _renderer = renderer;
    }

    /// <summary>Returns the batch PDF and its file name. The PDF holds students' fee data, so it is not logged.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetFeeInvoicesPdfQuery request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Fees, AccessRight.View, cancellationToken);

        var invoices = await _context.FeeInvoices.AsNoTracking()
            .Where(i => i.CampusId == campusId && i.BillingPeriod == request.BillingPeriod && i.Status != FeeInvoiceStatus.Voided)
            .InClass(_context, request.Level, request.Section)
            .OrderBy(i => i.Number)
            .ToListAsync(cancellationToken);
        if (invoices.Count == 0)
        {
            throw new NotFoundException(request.BillingPeriod, "FeeInvoices for the billing period");
        }

        var models = new List<FeeInvoicePdfModel>(invoices.Count);
        foreach (var invoice in invoices)
        {
            models.Add(await FeeInvoicePdfModelBuilder.BuildAsync(_context, invoice, cancellationToken));
        }

        return (_renderer.RenderMany(models), $"fee-invoices-{request.BillingPeriod}.pdf");
    }
}
