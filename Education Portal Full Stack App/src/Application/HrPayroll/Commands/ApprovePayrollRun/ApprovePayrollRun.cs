using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EducationPortal.Application.HrPayroll.Commands.ApprovePayrollRun;

/// <summary>
/// A second person approves a draft payroll run (EDP-59). Approval makes the run immutable, marks its loan instalments
/// recovered and closes the campus's payroll period, in the same save. The person who prepared the run is refused, even an administrator. Needs the Approve right
/// on HR &amp; Payroll and the run's campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Approve)]
public record ApprovePayrollRunCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The run's public id.</summary>
    public Guid RunId { get; init; }
}

public class ApprovePayrollRunCommandValidator : AbstractValidator<ApprovePayrollRunCommand>
{
    public ApprovePayrollRunCommandValidator()
    {
        RuleFor(c => c.RunId).NotEmpty();
    }
}

public class ApprovePayrollRunCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;
    private readonly IIdentityService _identity;
    private readonly ISecurityAuditLog _auditLog;

    public ApprovePayrollRunCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, TimeProvider clock, IIdentityService identity, ISecurityAuditLog auditLog)
    {
        _auditLog = auditLog;
        _identity = identity;
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(ApprovePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var runId = await _context.PayrollRuns.Where(r => r.SchoolId == schoolId).ResolveIdAsync(request.RunId, cancellationToken);
        var run = await _context.PayrollRuns
            .Include("_lines")
            .Include("_loanRecoveries")
            .FirstAsync(r => r.Id == runId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(run.CampusId, ModuleCode.HrPayroll, AccessRight.Approve, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, run.CampusId, DataLockSection.HrPayrollRuns, run.BillingMonth, cancellationToken);

        // The run refuses a second approval and the preparer itself; nothing changes before that check passes.
        if (run.Status != PayrollRunStatus.Draft)
        {
            throw CalendarRules.Invalid(nameof(request.RunId), ValidationMessages.PayrollRunNotDraft);
        }

        var approver = _user.Id ?? string.Empty;
        if (string.Equals(approver, run.PreparedBy, StringComparison.Ordinal))
        {
            throw CalendarRules.Invalid(nameof(request.RunId), ValidationMessages.PayrollSelfApproval);
        }

        run.Approve(approver, _clock.GetUtcNow());

        var instalmentIds = run.LoanRecoveries.Select(r => r.EmployeeLoanInstallmentId).ToHashSet();
        if (instalmentIds.Count > 0)
        {
            var loans = await _context.EmployeeLoans
                .Include("_installments")
                .Where(l => l.CampusId == run.CampusId && l.SchoolId == schoolId)
                .ToListAsync(cancellationToken);

            var due = loans.SelectMany(l => l.Installments).Where(i => instalmentIds.Contains(i.Id)).ToList();
            // A loan settled after the draft was prepared must not be deducted a second time (EDP-58).
            var settled = loans.Any(l => l.Status != EmployeeLoanStatus.Active && l.Installments.Any(i => instalmentIds.Contains(i.Id)));
            if (settled || due.Count != instalmentIds.Count || due.Any(i => i.IsRecovered))
            {
                throw CalendarRules.Invalid(nameof(request.RunId), ValidationMessages.PayrollInstalmentNotOpen);
            }

            foreach (var installment in due)
            {
                installment.MarkRecovered();
            }

            foreach (var loan in loans)
            {
                loan.SettleIfRecovered();
            }
        }

        // The ledger entry is queued in the same save as the approval (EDP-59); the ledger job posts it later.
        _context.PayrollPostings.Add(PayrollPosting.Queue(run));
        await PayslipNotifications.QueueAsync(_context, _identity, run, _clock.GetUtcNow(), cancellationToken);
        var closedPeriod = await PayrollPeriodClose.ApplyAsync(_context, _clock, run, approver, cancellationToken);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // The run was recalculated or approved by another request after it was read here.
            throw CalendarRules.Invalid(nameof(request.RunId), ValidationMessages.PayrollRunNotDraft);
        }

        if (closedPeriod is not null)
        {
            await _auditLog.WriteAsync(
                SecurityAuditEventType.PeriodLockChanged,
                SecurityAuditOutcome.Success,
                targetType: nameof(PeriodLock),
                targetId: closedPeriod.Id.ToString(CultureInfo.InvariantCulture));
        }
    }
}
