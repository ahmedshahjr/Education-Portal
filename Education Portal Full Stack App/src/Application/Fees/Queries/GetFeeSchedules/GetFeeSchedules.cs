using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeSchedules;

/// <summary>
/// The fee schedules of the campuses the user may see, with the currency of the school's country (EDP-39). Filter by campus
/// and year. Needs the Fees module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeSchedulesQuery
{
    public Guid? CampusId { get; init; }

    public string? AcademicYear { get; init; }
}

public class GetFeeSchedulesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;

    public GetFeeSchedulesQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<FeeScheduleDto>> Handle(GetFeeSchedulesQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken);
        var currency = await SchoolCurrency.LoadAsync(_context, _tenant.SchoolId, cancellationToken);

        var query = _context.FeeSchedules.AsNoTracking().AsQueryable();
        if (allowed is not null)
        {
            query = query.Where(s => allowed.Contains(s.CampusId));
        }

        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            query = query.Where(s => s.CampusId == campusId);
        }

        if (!string.IsNullOrWhiteSpace(request.AcademicYear))
        {
            var year = request.AcademicYear.Trim();
            query = query.Where(s => s.AcademicYear == year);
        }

        var rows = await (
            from s in query
            join h in _context.FeeHeads.AsNoTracking() on s.FeeHeadId equals h.Id
            join c in _context.Campuses.AsNoTracking() on s.CampusId equals c.Id
            orderby c.Code, s.AcademicYear, s.Level, h.Code
            select new FeeScheduleDto(
                s.PublicId,
                c.PublicId,
                s.AcademicYear,
                s.Level,
                h.PublicId,
                h.Code,
                s.Amount,
                currency.CurrencyCode,
                currency.CurrencyDecimals,
                s.DueDay,
                s.LateFeePerDay,
                s.LateFeeCap,
                s.SiblingDiscountPercent))
            .ToListAsync(cancellationToken);

        return rows;
    }
}
