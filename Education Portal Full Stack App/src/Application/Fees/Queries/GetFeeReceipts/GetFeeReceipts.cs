using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeReceipts;

/// <summary>
/// The counter receipts of the campuses the user may see, newest first (EDP-42). Filter by campus, received-on date range,
/// payment mode and section. Needs the Fees module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeReceiptsQuery
{
    public Guid? CampusId { get; init; }

    /// <summary>The first day received, inclusive. Only its UTC date is used, so a date picked at midnight UTC is that day.</summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>The last day received, inclusive. Only its UTC date is used.</summary>
    public DateTimeOffset? To { get; init; }

    public PaymentMethod? Method { get; init; }

    /// <summary>
    /// A section name. Keeps the receipts of invoices whose student is in a section with that name, for the invoice's year.
    /// Blank lists every section.
    /// </summary>
    public string? Section { get; init; }
}

public class GetFeeReceiptsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    private readonly IIdentityService _identity;

    public GetFeeReceiptsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identity)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identity = identity;
    }

    public async Task<IReadOnlyList<FeeReceiptDto>> Handle(GetFeeReceiptsQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken);

        var query = _context.FeeReceipts.AsNoTracking().AsQueryable();
        if (allowed is not null)
        {
            query = query.Where(r => allowed.Contains(r.CampusId));
        }

        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            query = query.Where(r => r.CampusId == campusId);
        }

        if (request.From is { } from)
        {
            var firstDay = DateOnly.FromDateTime(from.UtcDateTime);
            query = query.Where(r => r.ReceivedOn >= firstDay);
        }

        if (request.To is { } to)
        {
            var lastDay = DateOnly.FromDateTime(to.UtcDateTime);
            query = query.Where(r => r.ReceivedOn <= lastDay);
        }

        if (request.Method is { } method)
        {
            query = query.Where(r => r.Method == method);
        }

        var sectionName = request.Section?.Trim();
        if (!string.IsNullOrEmpty(sectionName))
        {
            // The receipt's invoice belongs to a student enrolled, for the invoice's year, in a class with a section of this name.
            query = query.Where(r => _context.FeeInvoices.Any(i =>
                i.Id == r.FeeInvoiceId
                && _context.Enrolments.Any(e =>
                    e.StudentUserDetailsId == i.StudentUserDetailsId
                    && e.Status == EnrolmentStatus.Active
                    && _context.ClassOfferings.Any(o =>
                        o.Id == e.ClassOfferingId
                        && o.AcademicYear == i.AcademicYear
                        && o.CampusId == i.CampusId
                        && _context.Sections.Any(sec => sec.ClassOfferingId == o.Id && sec.Name == sectionName)))));
        }

        var placements = StudentPlacements.From(_context);
        var receipts = await (
            from r in query
            join i in _context.FeeInvoices.AsNoTracking() on r.FeeInvoiceId equals i.Id
            join c in _context.Campuses.AsNoTracking() on r.CampusId equals c.Id
            join p in _context.UserDetails.AsNoTracking() on i.StudentUserDetailsId equals p.Id
            orderby r.Created descending
            select new FeeReceiptDto(
                r.PublicId,
                r.Number,
                i.PublicId,
                i.Number,
                c.PublicId,
                r.Amount,
                r.Method,
                r.ReceivedOn,
                r.Reference,
                _context.FeeReceiptReversals.Any(v => v.FeeReceiptId == r.Id),
                p.FirstName + " " + p.LastName,
                r.CollectedBy,
                placements
                    .Where(s => s.StudentUserDetailsId == i.StudentUserDetailsId && s.CampusId == i.CampusId && s.AcademicYear == i.AcademicYear)
                    .Select(s => s.SectionName)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        var names = await AccountNames.ResolveAsync(_identity, receipts.Select(r => r.CollectedBy).OfType<string>());
        return receipts.Select(r => r.CollectedBy is { } id ? r with { CollectedBy = names[id] } : r).ToList();
    }
}
