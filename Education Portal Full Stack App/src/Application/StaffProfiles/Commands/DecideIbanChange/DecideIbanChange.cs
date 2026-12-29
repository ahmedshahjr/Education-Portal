using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Commands.DecideIbanChange;

/// <summary>
/// Approves or rejects a pending bank account change (EDP-52, owner dual control). Needs the Approve right on the member's
/// campus, and the person who requested the change cannot decide it. Approval puts the new account on the profile.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Approve)]
public record DecideIbanChangeCommand
{
    public Guid ChangeId { get; init; }

    /// <summary>True to approve, false to reject.</summary>
    public bool Approve { get; init; }
}

public class DecideIbanChangeCommandValidator : AbstractValidator<DecideIbanChangeCommand>
{
    public DecideIbanChangeCommandValidator()
    {
        RuleFor(c => c.ChangeId).NotEmpty();
    }
}

public class DecideIbanChangeCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IUser _user;
    private readonly TimeProvider _timeProvider;
    private readonly ISecurityAuditLog _auditLog;

    public DecideIbanChangeCommandHandler(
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

    public async Task Handle(DecideIbanChangeCommand request, CancellationToken cancellationToken)
    {
        var changeId = await _context.StaffIbanChanges.ResolveIdAsync(request.ChangeId, cancellationToken);
        var change = await _context.StaffIbanChanges.FirstAsync(c => c.Id == changeId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(change.CampusId, ModuleCode.HrPayroll, AccessRight.Approve, cancellationToken);

        var decider = _user.Id ?? throw new ForbiddenAccessException();
        if (string.Equals(decider, change.CreatedBy, StringComparison.Ordinal))
        {
            throw Invalid(nameof(request.ChangeId), ValidationMessages.StaffIbanOwnRequest);
        }

        if (change.Status != IbanChangeStatus.Pending)
        {
            throw Invalid(nameof(request.ChangeId), ValidationMessages.StaffIbanChangeNotPending);
        }

        change.Decide(request.Approve, decider, _timeProvider.GetUtcNow());
        if (request.Approve)
        {
            var profile = await _context.StaffProfiles.FirstAsync(s => s.Id == change.StaffProfileId, cancellationToken);
            profile.SetIban(change.IbanEncrypted, change.IbanLast4, change.IbanBlindIndex);
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLog.WriteAsync(
            SecurityAuditEventType.StaffIbanChangeDecided,
            SecurityAuditOutcome.Success,
            targetType: nameof(StaffIbanChange),
            targetId: request.ChangeId.ToString());
    }

    private static EducationPortal.Application.Common.Exceptions.ValidationException Invalid(string property, string message) =>
        new([new ValidationFailure(property, message)]);
}
