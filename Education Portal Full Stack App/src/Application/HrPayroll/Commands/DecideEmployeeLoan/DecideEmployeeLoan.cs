using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.DecideEmployeeLoan;

/// <summary>
/// A second person approves or rejects a pending employee loan (EDP-58). Approval creates the instalments. The person who
/// requested the loan is refused. Needs the Approve right on HR and payroll and the campus of the loan.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Approve)]
public record DecideEmployeeLoanCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The loan's public id.</summary>
    public Guid LoanId { get; init; }

    public bool Approve { get; init; }
}

public class DecideEmployeeLoanCommandValidator : AbstractValidator<DecideEmployeeLoanCommand>
{
    public DecideEmployeeLoanCommandValidator()
    {
        RuleFor(c => c.LoanId).NotEmpty();
    }
}

public class DecideEmployeeLoanCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;
    private readonly ISecurityAuditLog _auditLog;

    public DecideEmployeeLoanCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, TimeProvider clock, ISecurityAuditLog auditLog)
    {
        _auditLog = auditLog;
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(DecideEmployeeLoanCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var loanId = await _context.EmployeeLoans.Where(l => l.SchoolId == schoolId).ResolveIdAsync(request.LoanId, cancellationToken);
        var loan = await _context.EmployeeLoans.Include("_installments").FirstAsync(l => l.Id == loanId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(loan.CampusId, ModuleCode.HrPayroll, AccessRight.Approve, cancellationToken);

        var decider = _user.Id ?? string.Empty;
        if (loan.Status != EmployeeLoanStatus.Pending)
        {
            throw CalendarRules.Invalid(nameof(request.LoanId), ValidationMessages.LoanNotPending);
        }

        // Segregation of duties: the requester never decides their own loan (the domain refuses it too).
        if (string.Equals(decider, loan.CreatedBy, StringComparison.Ordinal))
        {
            throw CalendarRules.Invalid(nameof(request.LoanId), ValidationMessages.LoanSelfDecision);
        }

        var now = _clock.GetUtcNow();
        if (request.Approve)
        {
            loan.Approve(decider, now);
        }
        else
        {
            loan.Reject(decider, now);
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLog.WriteAsync(
            SecurityAuditEventType.EmployeeLoanDecided,
            SecurityAuditOutcome.Success,
            targetType: nameof(EmployeeLoan),
            targetId: loan.PublicId.ToString());
    }
}
