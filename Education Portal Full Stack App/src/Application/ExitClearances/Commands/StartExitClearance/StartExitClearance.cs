using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.ExitClearances.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.ExitClearances.Commands.StartExitClearance;

/// <summary>
/// Opens the exit of a principal, teacher or other staff member with the 3-department clearance (EDP-54). Needs the HR &amp;
/// Payroll module and the Create right on the campus. A person has one open exit at a time.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Create)]
public record StartExitClearanceCommand
{
    /// <summary>The campus of the exit: the campus public id.</summary>
    public Guid CampusId { get; init; }

    /// <summary>The staff member's person public id.</summary>
    public Guid StaffId { get; init; }

    public ExitType Type { get; init; }

    /// <summary>The last day of work.</summary>
    public DateOnly ExitDate { get; init; }

    /// <summary>Why the person leaves. Required, up to 500 characters.</summary>
    public string Reason { get; init; } = string.Empty;
}

public class StartExitClearanceCommandValidator : AbstractValidator<StartExitClearanceCommand>
{
    public StartExitClearanceCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.StaffId).NotEmpty();
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason) && reason.Trim().Length <= ExitClearance.ReasonMaxLength)
            .WithMessage(_ => ValidationMessages.ExitReasonRequired);
    }
}

public class StartExitClearanceCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public StartExitClearanceCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(StartExitClearanceCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

        // Looked up through the tenant-filtered queries, so another school's campus or person is a 404.
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);

        var staffId = await _context.UserDetails.ResolveIdAsync(request.StaffId, cancellationToken);
        var userType = await _context.UserDetails.AsNoTracking()
            .Where(u => u.Id == staffId)
            .Select(u => u.UserType)
            .SingleAsync(cancellationToken);

        if (userType is UserType.Student or UserType.Parent)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.StaffId), ValidationMessages.ExitStaffOnly)]);
        }

        var alreadyOpen = await _context.ExitClearances.AnyAsync(
            e => e.StaffUserDetailsId == staffId && e.CompletedAt == null, cancellationToken);
        if (alreadyOpen)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.StaffId), ValidationMessages.ExitAlreadyOpen)]);
        }

        var exit = ExitClearance.Start(schoolId, campusId, staffId, request.Type, request.ExitDate, request.Reason);
        await ExitClearanceChecks.ClearAutomaticallyAsync(_context, exit, _timeProvider.GetUtcNow(), cancellationToken);
        _context.ExitClearances.Add(exit);
        await _context.SaveChangesAsync(cancellationToken);

        return exit.PublicId;
    }
}
