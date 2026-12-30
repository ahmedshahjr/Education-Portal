using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.SettleEmployeeLoan;

/// <summary>
/// Records that the balance of an active loan was repaid outside its schedule (EDP-58): an early settlement, or a deduction
/// at the final exit of a staff member who has an exit clearance. Neither the requester nor the borrower can record it
/// (SEC-AUTHZ-09), and a closed payroll period (EDP-6) refuses it. Needs the Approve right on HR and payroll and the
/// campus of the loan.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Approve)]
public record SettleEmployeeLoanCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The loan's public id.</summary>
    public Guid LoanId { get; init; }

    public EmployeeLoanAdjustmentType Type { get; init; }

    public DateOnly SettledOn { get; init; }

    /// <summary>How it was repaid, for example a receipt number.</summary>
    public string Note { get; init; } = string.Empty;
}

public class SettleEmployeeLoanCommandValidator : AbstractValidator<SettleEmployeeLoanCommand>
{
    public SettleEmployeeLoanCommandValidator()
    {
        RuleFor(c => c.LoanId).NotEmpty();
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.SettledOn).NotEqual(default(DateOnly));
        RuleFor(c => c.Note).NotEmpty().MaximumLength(EmployeeLoanAdjustment.NoteMaxLength);
    }
}

public class SettleEmployeeLoanCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly IIdentityService _identity;
    private readonly IRequestTimeZone _timeZone;
    private readonly TimeProvider _clock;
    private readonly ISecurityAuditLog _auditLog;

    public SettleEmployeeLoanCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, IIdentityService identity, IRequestTimeZone timeZone, TimeProvider clock, ISecurityAuditLog auditLog)
    {
        _auditLog = auditLog;
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
        _identity = identity;
        _timeZone = timeZone;
        _clock = clock;
    }

    public async Task Handle(SettleEmployeeLoanCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var loanId = await _context.EmployeeLoans.Where(l => l.SchoolId == schoolId).ResolveIdAsync(request.LoanId, cancellationToken);
        var loan = await _context.EmployeeLoans
            .Include("_installments")
            .Include(l => l.Adjustment)
            .FirstAsync(l => l.Id == loanId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(loan.CampusId, ModuleCode.HrPayroll, AccessRight.Approve, cancellationToken);

        if (loan.Status != EmployeeLoanStatus.Active || loan.OutstandingBalance <= 0)
        {
            throw CalendarRules.Invalid(nameof(request.LoanId), ValidationMessages.LoanNotActive);
        }

        var recorder = _user.Id ?? string.Empty;
        if (string.Equals(recorder, loan.CreatedBy, StringComparison.Ordinal)
            || await _identity.FindPersonIdOfAccountAsync(recorder) == loan.UserDetailsId)
        {
            throw CalendarRules.Invalid(nameof(request.LoanId), ValidationMessages.LoanSettlementOwnLoan);
        }

        var zone = await _timeZone.GetAsync(cancellationToken);
        if (request.SettledOn > DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), zone).DateTime))
        {
            throw CalendarRules.Invalid(nameof(request.SettledOn), ValidationMessages.LoanSettlementInFuture);
        }

        await DataLockRules.EnsureOpenAsync(_context, _clock, loan.CampusId, DataLockSection.HrPayrollRuns, request.SettledOn, cancellationToken);
        await EnsureNotInDraftPayrollAsync(loan, cancellationToken);

        if (request.Type == EmployeeLoanAdjustmentType.FinalExitDeduction
            && !await _context.ExitClearances.AnyAsync(e => e.StaffUserDetailsId == loan.UserDetailsId, cancellationToken))
        {
            throw CalendarRules.Invalid(nameof(request.Type), ValidationMessages.LoanExitDeductionWithoutExit);
        }

        loan.Settle(request.Type, request.SettledOn, request.Note, recorder);
        await _context.SaveChangesAsync(cancellationToken);
        await _auditLog.WriteAsync(
            SecurityAuditEventType.EmployeeLoanSettled,
            SecurityAuditOutcome.Success,
            targetType: nameof(EmployeeLoan),
            targetId: loan.PublicId.ToString());
    }

    /// <summary>A draft run that deducts an instalment would collect it a second time once approved.</summary>
    private async Task EnsureNotInDraftPayrollAsync(EmployeeLoan loan, CancellationToken cancellationToken)
    {
        var open = loan.Installments.Where(i => !i.IsRecovered).Select(i => i.Id).ToList();
        if (await _context.PayrollLoanRecoveries.AnyAsync(r => open.Contains(r.EmployeeLoanInstallmentId), cancellationToken))
        {
            throw CalendarRules.Invalid(nameof(SettleEmployeeLoanCommand.LoanId), ValidationMessages.LoanInDraftPayroll);
        }
    }
}
