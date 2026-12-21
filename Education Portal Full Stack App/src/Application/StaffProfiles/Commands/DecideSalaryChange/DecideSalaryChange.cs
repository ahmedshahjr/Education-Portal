using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Commands.DecideSalaryChange;

/// <summary>
/// Approves or rejects a pending salary change (EDP-52, owner dual control). The approver needs the Approve right on the
/// campus and must not be the person who requested the change. Approving sets the salary on the staff profile. Each decision
/// is written to the security audit log without the amount.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Approve)]
public record DecideSalaryChangeCommand
{
    /// <summary>The salary change request being decided.</summary>
    public Guid ChangeId { get; init; }

    /// <summary>True to approve, false to reject.</summary>
    public bool Approve { get; init; }
}

public class DecideSalaryChangeCommandValidator : AbstractValidator<DecideSalaryChangeCommand>
{
    public DecideSalaryChangeCommandValidator()
    {
        RuleFor(c => c.ChangeId).NotEmpty();
    }
}

public class DecideSalaryChangeCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IUser _user;
    private readonly TimeProvider _timeProvider;
    private readonly ISecurityAuditLog _auditLog;

    public DecideSalaryChangeCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IUser user,
        TimeProvider timeProvider,
        ISecurityAuditLog auditLog)
    {
        _context = context;
        _campusAccess = campusAccess;
        _user = user;
        _timeProvider = timeProvider;
        _auditLog = auditLog;
    }

    public async Task Handle(DecideSalaryChangeCommand request, CancellationToken cancellationToken)
    {
        var changeId = await _context.StaffSalaryChanges.ResolveIdAsync(request.ChangeId, cancellationToken);
        var change = await _context.StaffSalaryChanges.FirstAsync(c => c.Id == changeId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(change.CampusId, ModuleCode.HrPayroll, AccessRight.Approve, cancellationToken);

        var decider = _user.Id ?? throw new ForbiddenAccessException();
        if (string.Equals(decider, change.CreatedBy, StringComparison.Ordinal))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.ChangeId), ValidationMessages.StaffSalaryOwnRequest)]);
        }

        if (change.Status != SalaryChangeStatus.Pending)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.ChangeId), ValidationMessages.StaffSalaryChangeNotPending)]);
        }

        var now = _timeProvider.GetUtcNow();
        if (request.Approve)
        {
            change.Approve(decider, now);
            var profile = await _context.StaffProfiles.FirstAsync(s => s.Id == change.StaffProfileId, cancellationToken);
            profile.SetMonthlySalary(change.Amount);
        }
        else
        {
            change.Reject(decider, now);
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLog.WriteAsync(
            SecurityAuditEventType.StaffSalaryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(StaffSalaryChange),
            targetId: change.PublicId.ToString());
    }
}
