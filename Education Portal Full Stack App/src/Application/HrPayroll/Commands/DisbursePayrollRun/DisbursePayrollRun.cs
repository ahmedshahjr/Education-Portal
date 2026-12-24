using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.DisbursePayrollRun;

/// <summary>
/// The accountant marks an approved payroll run as disbursed (EDP-59): the salaries have been paid out. A draft run is refused,
/// and a disbursed run is immutable like an approved one, so it is never disbursed again. The disbursement is audited. Needs
/// the HR &amp; Payroll module and the Export right on the run's campus. No data lock applies: disbursing changes no figures.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Export)]
public record DisbursePayrollRunCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The run's public id.</summary>
    public Guid RunId { get; init; }
}

public class DisbursePayrollRunCommandValidator : AbstractValidator<DisbursePayrollRunCommand>
{
    public DisbursePayrollRunCommandValidator()
    {
        RuleFor(c => c.RunId).NotEmpty();
    }
}

public class DisbursePayrollRunCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public DisbursePayrollRunCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, ISecurityAuditLog auditLog, IUser user, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _context = context;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(DisbursePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var runId = await _context.PayrollRuns.Where(r => r.SchoolId == schoolId).ResolveIdAsync(request.RunId, cancellationToken);
        var run = await _context.PayrollRuns.FirstAsync(r => r.Id == runId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(run.CampusId, ModuleCode.HrPayroll, AccessRight.Export, cancellationToken);

        if (run.Status == PayrollRunStatus.Disbursed)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.RunId), ValidationMessages.PayrollRunAlreadyDisbursed)]);
        }

        if (run.Status != PayrollRunStatus.Approved)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.RunId), ValidationMessages.PayrollRunNotApprovedForDisbursement)]);
        }

        run.Disburse(_user.Id ?? string.Empty, _clock.GetUtcNow());

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another request disbursed (or changed) the run first; its save wins and this one is refused.
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.RunId), ValidationMessages.PayrollRunAlreadyDisbursed)]);
        }

        await _auditLog.WriteAsync(
            SecurityAuditEventType.PayrollRunDisbursed,
            SecurityAuditOutcome.Success,
            targetType: nameof(PayrollRun),
            targetId: run.PublicId.ToString());
    }
}
