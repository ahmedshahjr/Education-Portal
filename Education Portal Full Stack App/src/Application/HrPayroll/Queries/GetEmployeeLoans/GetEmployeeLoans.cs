using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetEmployeeLoans;

/// <summary>The employee loans of one campus with their schedules, newest first (EDP-58). Needs the View right on HR and payroll and the campus.</summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetEmployeeLoansQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id.</summary>
    public Guid CampusId { get; init; }

    /// <summary>Only loans in this state, or every state when <c>null</c>.</summary>
    public EmployeeLoanStatus? Status { get; init; }
}

public class GetEmployeeLoansQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetEmployeeLoansQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<EmployeeLoanDto>> Handle(GetEmployeeLoansQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        var loans = await _context.EmployeeLoans
            .AsNoTracking()
            .Include("_installments")
            .Where(l => l.CampusId == campusId && (request.Status == null || l.Status == request.Status))
            .OrderByDescending(l => l.Id)
            .ToListAsync(cancellationToken);

        var installmentIds = loans.SelectMany(l => l.Installments).Select(i => i.Id).ToList();
        var recoveredIn = await _context.PayrollLoanRecoveries
            .AsNoTracking()
            .Where(r => installmentIds.Contains(r.EmployeeLoanInstallmentId))
            .Join(_context.PayrollRuns.AsNoTracking(), r => r.PayrollRunId, run => run.Id, (r, run) => new { r.EmployeeLoanInstallmentId, run.BillingMonth })
            .ToDictionaryAsync(r => r.EmployeeLoanInstallmentId, r => r.BillingMonth, cancellationToken);

        var staffIds = loans.Select(l => l.UserDetailsId).Distinct().ToList();
        var staff = await _context.UserDetails
            .AsNoTracking()
            .Where(u => staffIds.Contains(u.Id))
            .Select(u => new { u.Id, u.PublicId, u.FirstName, u.LastName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        return loans.Select(loan =>
        {
            var person = staff.GetValueOrDefault(loan.UserDetailsId);
            var schedule = loan.Installments
                .OrderBy(i => i.Number)
                .Select(i => new EmployeeLoanInstallmentDto(i.Number, i.DueMonth, i.Amount, i.IsRecovered, recoveredIn.TryGetValue(i.Id, out var month) ? month : null))
                .ToList();
            return new EmployeeLoanDto(
                loan.PublicId,
                loan.LoanNumber,
                person?.PublicId ?? Guid.Empty,
                person is null ? string.Empty : $"{person.FirstName} {person.LastName}",
                request.CampusId,
                loan.Principal,
                loan.InstallmentCount,
                loan.StartRecoveryMonth,
                loan.Reason,
                loan.Status,
                // A loan waiting for a decision has no schedule yet: all of it is still to be repaid if it is approved.
                loan.Status == EmployeeLoanStatus.Pending ? loan.Principal : schedule.Where(i => !i.IsRecovered).Sum(i => i.Amount),
                schedule);
        }).ToList();
    }
}
