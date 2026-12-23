using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetPayrollRun;

/// <summary>One payroll run with every staff member's pay (EDP-59). Needs the View right on HR &amp; Payroll and the run's campus.</summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetPayrollRunQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The run's public id.</summary>
    public Guid RunId { get; init; }
}

public class GetPayrollRunQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;

    public GetPayrollRunQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
    }

    public async Task<PayrollRunDetailDto> Handle(GetPayrollRunQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var runId = await _context.PayrollRuns.Where(r => r.SchoolId == schoolId).ResolveIdAsync(request.RunId, cancellationToken);
        var run = await _context.PayrollRuns
            .AsNoTracking()
            .Include("_lines")
            .FirstAsync(r => r.Id == runId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(run.CampusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        var staffIds = run.Lines.Select(l => l.UserDetailsId).ToList();
        var staff = await _context.UserDetails
            .AsNoTracking()
            .Where(u => staffIds.Contains(u.Id))
            .Select(u => new { u.Id, u.PublicId, u.FirstName, u.LastName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var campusPublicId = await _context.Campuses.Where(c => c.Id == run.CampusId).Select(c => c.PublicId).SingleAsync(cancellationToken);

        // The run's ledger posting, if the ledger job has made one: its status and the public id of the voucher it produced.
        var posting = await _context.PayrollPostings
            .AsNoTracking()
            .Where(p => p.PayrollRunId == run.Id)
            .Select(p => new { p.Status, VoucherId = (Guid?)p.JournalEntry!.PublicId })
            .FirstOrDefaultAsync(cancellationToken);
        var lines = run.Lines
            .OrderBy(l => l.Id)
            .Select(l =>
            {
                var person = staff.GetValueOrDefault(l.UserDetailsId);
                return new PayrollLineDto(
                    person?.PublicId ?? Guid.Empty,
                    person is null ? string.Empty : $"{person.FirstName} {person.LastName}",
                    l.Basic,
                    l.Allowances,
                    l.UnpaidLeave,
                    l.LoanDeductions,
                    l.NetPay,
                    l.StatutoryDeductions);
            })
            .ToList();

        return new PayrollRunDetailDto(
            run.PublicId,
            campusPublicId,
            run.BillingMonth,
            run.Status,
            run.TotalBasic,
            run.TotalDeductions,
            run.TotalNet,
            CanApprove: run.Status == PayrollRunStatus.Draft && run.PreparedBy != (_user.Id ?? string.Empty),
            run.ApprovedAt,
            lines,
            posting?.Status,
            posting?.VoucherId);
    }
}
