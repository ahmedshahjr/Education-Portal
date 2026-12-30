using EducationPortal.Domain.Common;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.RecalculatePayrollRun;

/// <summary>
/// Recalculates a draft payroll run (EDP-59) after a salary, loan or leave changed. The run is calculated afresh, so no loan
/// instalment is deducted twice, and the person who recalculates becomes its preparer. A closed payroll period (EDP-6)
/// refuses it. Needs the HR &amp; Payroll module and the Create right on the run's campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Create)]
public record RecalculatePayrollRunCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The run's public id.</summary>
    public Guid RunId { get; init; }
}

public class RecalculatePayrollRunCommandValidator : AbstractValidator<RecalculatePayrollRunCommand>
{
    public RecalculatePayrollRunCommandValidator()
    {
        RuleFor(c => c.RunId).NotEmpty();
    }
}

public class RecalculatePayrollRunCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public RecalculatePayrollRunCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(RecalculatePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var runId = await _context.PayrollRuns.Where(r => r.SchoolId == schoolId).ResolveIdAsync(request.RunId, cancellationToken);
        var run = await _context.PayrollRuns
            .Include("_lines")
            .Include("_loanRecoveries")
            .FirstAsync(r => r.Id == runId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(run.CampusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, run.CampusId, DataLockSection.HrPayrollRuns, run.BillingMonth, cancellationToken);

        if (run.Status != PayrollRunStatus.Draft)
        {
            throw CalendarRules.Invalid(nameof(request.RunId), ValidationMessages.PayrollRunNotDraft);
        }

        var inputs = await PayrollInputsReader.ReadAsync(_context, schoolId, run.CampusId, run.BillingMonth, cancellationToken);
        if (inputs.Staff.Count == 0)
        {
            throw CalendarRules.Invalid(nameof(request.RunId), ValidationMessages.PayrollNoSalariedStaff);
        }

        try
        {
            run.Recalculate(_user.Id ?? string.Empty, inputs.Staff, inputs.LoanDues, inputs.UnpaidLeave, inputs.NonWorkingDays, inputs.StatutoryRates);
        }
        catch (PayrollDeductionsExceedBasicException)
        {
            throw CalendarRules.Invalid(nameof(request.RunId), ValidationMessages.PayrollDeductionsExceedBasic);
        }

        // Only the lines may have changed. Writing the run itself too moves its row version, so an approval of the old figures
        // that is racing with this one is refused.
        run.LastModified = _clock.GetUtcNow();

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.RunId), ValidationMessages.PayrollRunNotDraft)]);
        }
    }
}
