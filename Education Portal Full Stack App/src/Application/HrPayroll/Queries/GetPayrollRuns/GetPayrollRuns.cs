using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetPayrollRuns;

/// <summary>The monthly payroll runs of one campus, newest month first (EDP-59). Needs the View right on HR &amp; Payroll and the campus.</summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetPayrollRunsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id.</summary>
    public Guid CampusId { get; init; }

    /// <summary>Only runs in this state, or every state when <c>null</c>.</summary>
    public PayrollRunStatus? Status { get; init; }

    /// <summary>Only the run of this billing month (any day of the month), or every month when <c>null</c>.</summary>
    public DateOnly? Month { get; init; }
}

public class GetPayrollRunsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly IIdentityService _identity;

    public GetPayrollRunsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, IIdentityService identity)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identity = identity;
        _tenant = tenant;
        _user = user;
    }

    public async Task<IReadOnlyList<PayrollRunSummaryDto>> Handle(GetPayrollRunsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        IQueryable<PayrollRun> query = _context.PayrollRuns
            .AsNoTracking()
            .Include("_lines")
            .Where(r => r.CampusId == campusId && (request.Status == null || r.Status == request.Status));
        if (request.Month is { } month)
        {
            var billingMonth = new DateOnly(month.Year, month.Month, 1);
            query = query.Where(r => r.BillingMonth == billingMonth);
        }

        var runs = await query
            .OrderByDescending(r => r.BillingMonth)
            .ToListAsync(cancellationToken);

        // The same few people prepare and approve every month, so each account is looked up once.
        var names = new Dictionary<string, string?>();
        foreach (var accountId in runs.SelectMany(r => new[] { r.PreparedBy, r.ApprovedBy }).OfType<string>().Distinct())
        {
            names[accountId] = await AccountStaffName.ReadAsync(_context, _identity, accountId, cancellationToken);
        }

        var me = _user.Id ?? string.Empty;
        return runs.Select(run => new PayrollRunSummaryDto(
            run.PublicId,
            request.CampusId,
            run.BillingMonth,
            run.Status,
            run.Lines.Count,
            run.TotalGross,
            run.TotalDeductions,
            run.TotalNet,
            CanApprove: run.Status == PayrollRunStatus.Draft && run.PreparedBy != me,
            run.ApprovedAt,
            names.GetValueOrDefault(run.PreparedBy),
            run.ApprovedBy is null ? null : names.GetValueOrDefault(run.ApprovedBy))).ToList();
    }
}
