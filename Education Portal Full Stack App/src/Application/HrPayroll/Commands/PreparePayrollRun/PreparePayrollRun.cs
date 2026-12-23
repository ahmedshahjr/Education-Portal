using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.PreparePayrollRun;

/// <summary>
/// Prepares the draft monthly payroll of a campus (EDP-59): every staff member with a salary, less the loan instalments due in
/// the month. One run per campus and month, and a closed payroll period (EDP-6) refuses it. Needs the HR &amp; Payroll module
/// and the Create right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Create)]
public record PreparePayrollRunCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id.</summary>
    public Guid CampusId { get; init; }

    /// <summary>The billing month. Any day in the month is accepted; the run is kept on its first day.</summary>
    public DateOnly BillingMonth { get; init; }
}

public class PreparePayrollRunCommandValidator : AbstractValidator<PreparePayrollRunCommand>
{
    public PreparePayrollRunCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.BillingMonth).NotEqual(default(DateOnly));
    }
}

public class PreparePayrollRunCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public PreparePayrollRunCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task<Guid> Handle(PreparePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);

        var month = new DateOnly(request.BillingMonth.Year, request.BillingMonth.Month, 1);
        await DataLockRules.EnsureOpenAsync(_context, _clock, campusId, DataLockSection.HrPayrollRuns, month, cancellationToken);

        var exists = await _context.PayrollRuns.AnyAsync(r => r.CampusId == campusId && r.BillingMonth == month, cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException("A payroll run already exists for this campus and month.");
        }

        var staff = await _context.StaffProfiles
            .AsNoTracking()
            .Where(s => s.CampusId == campusId && s.MonthlySalary != null)
            .Select(s => new PayrollRun.StaffPay(s.UserDetailsId, s.MonthlySalary!.Value))
            .ToListAsync(cancellationToken);

        var staffIds = staff.Select(s => s.UserDetailsId).ToHashSet();
        var dues = await _context.EmployeeLoans
            .AsNoTracking()
            .Include("_installments")
            .Where(l => l.CampusId == campusId && l.Status == EmployeeLoanStatus.Active)
            .ToListAsync(cancellationToken);

        var loanDues = dues
            .Where(l => staffIds.Contains(l.UserDetailsId))
            .SelectMany(l => l.Installments
                .Where(i => i.DueMonth == month && !i.IsRecovered)
                .Select(i => new PayrollRun.LoanDue(l.UserDetailsId, i.Id, i.Amount)))
            .ToList();

        var monthEnd = month.AddMonths(1).AddDays(-1);
        var unpaidLeave = await _context.LeaveApplications
            .AsNoTracking()
            .Where(l => l.CampusId == campusId
                && l.Type == LeaveType.Unpaid
                && l.Status == LeaveStatus.Approved
                && l.StartDate <= monthEnd
                && l.EndDate >= month)
            .Select(l => new PayrollRun.UnpaidLeaveSpell(l.UserDetailsId, l.StartDate, l.EndDate))
            .ToListAsync(cancellationToken);

        var run = PayrollRun.Prepare(schoolId, campusId, month, _user.Id ?? string.Empty, staff, loanDues, unpaidLeave);
        _context.PayrollRuns.Add(run);
        await _context.SaveChangesAsync(cancellationToken);

        return run.PublicId;
    }
}
