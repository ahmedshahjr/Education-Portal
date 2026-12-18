using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.ExitClearances.Commands.ClearExitDepartment;

/// <summary>
/// Signs off one department (Library, Inventory or Loans) of a leaving staff member (EDP-54). Needs the HR &amp; Payroll module
/// and the Approve right on the exit's campus. Signing off again replaces the time and remarks.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Approve)]
public record ClearExitDepartmentCommand
{
    /// <summary>The exit's public id. The route names it; an id in the body is ignored.</summary>
    public Guid ExitId { get; init; }

    public ExitDepartment Department { get; init; }

    /// <summary>What the department found, for example a book still on loan. Optional, up to 500 characters.</summary>
    public string? Remarks { get; init; }
}

public class ClearExitDepartmentCommandValidator : AbstractValidator<ClearExitDepartmentCommand>
{
    public ClearExitDepartmentCommandValidator()
    {
        RuleFor(c => c.ExitId).NotEmpty();
        RuleFor(c => c.Department).IsInEnum();
        RuleFor(c => c.Remarks)
            .MaximumLength(ExitClearance.RemarksMaxLength)
            .WithMessage(_ => ValidationMessages.ExitRemarksTooLong)
            .When(c => c.Remarks is not null);
    }
}

public class ClearExitDepartmentCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public ClearExitDepartmentCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task Handle(ClearExitDepartmentCommand request, CancellationToken cancellationToken)
    {
        var exitId = await _context.ExitClearances.ResolveIdAsync(request.ExitId, cancellationToken);
        var exit = await _context.ExitClearances.FirstAsync(e => e.Id == exitId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(exit.CampusId, ModuleCode.HrPayroll, AccessRight.Approve, cancellationToken);

        if (exit.Status == ExitClearanceStatus.Completed)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.ExitId), ValidationMessages.ExitAlreadyCompleted)]);
        }

        // EDP-67: Library cannot clear while the leaving person still has a book on loan.
        if (request.Department == ExitDepartment.Library
            && await _context.LibraryLoans.AnyAsync(l => l.BorrowerUserDetailsId == exit.StaffUserDetailsId && l.ReturnDate == null, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.Department), ValidationMessages.LibraryStillBorrowing)]);
        }

        // EDP-68: Inventory cannot clear while the leaving person still holds an asset (open custody period).
        if (request.Department == ExitDepartment.Inventory
            && await _context.AssetCustodyLogs.AnyAsync(l => l.UserDetailsId == exit.StaffUserDetailsId && l.ReturnedOn == null, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.Department), ValidationMessages.InventoryStillHeld)]);
        }

        exit.Clear(request.Department, request.Remarks, _timeProvider.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
    }
}
