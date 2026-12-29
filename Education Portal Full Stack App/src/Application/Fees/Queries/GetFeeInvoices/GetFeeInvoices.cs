using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeInvoices;

/// <summary>
/// The fee invoices of the campuses the user may see, newest first (EDP-41). Filter by campus, billing period, status,
/// section and overdue only. Needs the Fees module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeInvoicesQuery
{
    public Guid? CampusId { get; init; }

    public string? BillingPeriod { get; init; }

    public FeeInvoiceStatus? Status { get; init; }

    /// <summary>When true, only the invoices past their due date that are still overdue.</summary>
    public bool OverdueOnly { get; init; }

    /// <summary>The section name the student is enrolled in for the invoice's year, such as "A". Blank lists every section.</summary>
    public string? Section { get; init; }
}

public class GetFeeInvoicesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetFeeInvoicesQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<FeeInvoiceDto>> Handle(GetFeeInvoicesQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken);

        var query = _context.FeeInvoices.AsNoTracking().AsQueryable();
        if (allowed is not null)
        {
            query = query.Where(i => allowed.Contains(i.CampusId));
        }

        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            query = query.Where(i => i.CampusId == campusId);
        }

        if (!string.IsNullOrWhiteSpace(request.BillingPeriod))
        {
            var period = request.BillingPeriod.Trim();
            query = query.Where(i => i.BillingPeriod == period);
        }

        if (request.Status is { } status)
        {
            query = query.Where(i => i.Status == status);
        }

        if (request.OverdueOnly)
        {
            query = query.Where(i => i.Status == FeeInvoiceStatus.Overdue);
        }

        var sectionName = request.Section?.Trim();
        if (!string.IsNullOrEmpty(sectionName))
        {
            // The section a student is enrolled in for the invoice's year, the same rule as the Section column.
            query = query.Where(i => (from e in _context.Enrolments.AsNoTracking()
                                      join o in _context.ClassOfferings.AsNoTracking() on e.ClassOfferingId equals o.Id
                                      join sec in _context.Sections.AsNoTracking() on o.Id equals sec.ClassOfferingId
                                      where e.StudentUserDetailsId == i.StudentUserDetailsId
                                          && e.Status == EnrolmentStatus.Active
                                          && o.AcademicYear == i.AcademicYear
                                          && o.CampusId == i.CampusId
                                      orderby sec.Name
                                      select sec.Name).FirstOrDefault() == sectionName);
        }

        var invoices =
            from i in query
            join p in _context.UserDetails.AsNoTracking() on i.StudentUserDetailsId equals p.Id
            join c in _context.Campuses.AsNoTracking() on i.CampusId equals c.Id
            orderby i.Created descending
            select new FeeInvoiceDto(
                i.PublicId,
                i.Number,
                p.PublicId,
                c.PublicId,
                i.AcademicYear,
                i.BillingPeriod,
                i.DueDate,
                i.Gross,
                i.Discount,
                i.Net,
                i.LateFine,
                i.Paid,
                i.Balance,
                i.Status,
                i.Tax,
                i.PreviousArrears,
                p.FirstName + " " + p.LastName,
                (from e in _context.Enrolments.AsNoTracking()
                 join o in _context.ClassOfferings.AsNoTracking() on e.ClassOfferingId equals o.Id
                 join sec in _context.Sections.AsNoTracking() on o.Id equals sec.ClassOfferingId
                 where e.StudentUserDetailsId == i.StudentUserDetailsId
                     && e.Status == EnrolmentStatus.Active
                     && o.AcademicYear == i.AcademicYear
                     && o.CampusId == i.CampusId
                 orderby sec.Name
                 select sec.Name).FirstOrDefault());

        return await invoices.ToListAsync(cancellationToken);
    }
}
