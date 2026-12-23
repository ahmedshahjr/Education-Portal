using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.ExitClearances.Commands.CompleteExitClearance;

/// <summary>
/// The principal's final sign-off of an exit (EDP-54). Refused until Library, Inventory and Loans have all cleared, and once
/// only: a completed exit is kept as the audit trail. Needs the HR &amp; Payroll module and the Approve right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Approve)]
public record CompleteExitClearanceCommand
{
    /// <summary>The exit's public id. The route names it; an id in the body is ignored.</summary>
    public Guid ExitId { get; init; }
}

public class CompleteExitClearanceCommandValidator : AbstractValidator<CompleteExitClearanceCommand>
{
    public CompleteExitClearanceCommandValidator()
    {
        RuleFor(c => c.ExitId).NotEmpty();
    }
}

public class CompleteExitClearanceCommandHandler
{
    private const string SubstituteCancelReason = "The substitute left the school (exit completed).";

    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;
    private readonly IIdentityService _identityService;

    public CompleteExitClearanceCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider, IIdentityService identityService)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
        _identityService = identityService;
    }

    public async Task Handle(CompleteExitClearanceCommand request, CancellationToken cancellationToken)
    {
        var exitId = await _context.ExitClearances.ResolveIdAsync(request.ExitId, cancellationToken);
        var exit = await _context.ExitClearances.FirstAsync(e => e.Id == exitId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(exit.CampusId, ModuleCode.HrPayroll, AccessRight.Approve, cancellationToken);

        if (exit.Status == ExitClearanceStatus.Completed)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.ExitId), ValidationMessages.ExitAlreadyCompleted)]);
        }

        // The courses of the person need another teacher first: a course always has one (EDP-54, timetable duties).
        var teachesCourses = await _context.Courses.AnyAsync(c => c.TeacherUserDetailsId == exit.StaffUserDetailsId, cancellationToken);
        if (teachesCourses)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.ExitId), ValidationMessages.ExitStillTeachesCourses)]);
        }

        if (!exit.AllDepartmentsCleared)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.ExitId), ValidationMessages.ExitDepartmentsNotCleared)]);
        }

        // The final settlement is part of the payroll of the exit date: a closed payroll period refuses it (EDP-6).
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, exit.CampusId, DataLockSection.HrPayrollRuns, exit.ExitDate, cancellationToken);

        // Sessions end before the exit is saved: if the sign-out fails, the exit stays open and nothing is lost.
        await _identityService.RevokeSessionsOfPersonAsync(exit.SchoolId, exit.StaffUserDetailsId);

        // Cover the leaver gave for lessons on or after the exit date is cancelled, so no timetable duty is left with them (EDP-54).
        var coverings = await _context.SubstituteAssignments
            .Where(a => a.SubstituteUserDetailsId == exit.StaffUserDetailsId && a.Status == SubstitutionStatus.Covered && a.Date >= exit.ExitDate)
            .ToListAsync(cancellationToken);
        foreach (var covering in coverings)
        {
            covering.Cancel(SubstituteCancelReason);
        }

        // A leaver who drives a vehicle is removed as its driver (EDP-54). The students' stops stay as they are.
        var drivenVehicles = await _context.Vehicles.Where(v => v.DriverUserDetailsId == exit.StaffUserDetailsId).ToListAsync(cancellationToken);
        foreach (var vehicle in drivenVehicles)
        {
            vehicle.ClearDriver();
        }

        exit.Complete(_timeProvider.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
    }
}
