using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.RevokeFeeConcession;

/// <summary>
/// Revokes an approved concession from an effective date (EDP-40). Past invoices stay unchanged; the concession is kept for
/// audit. A reason is mandatory. Needs the Fees module with the Approve right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Approve)]
public record RevokeFeeConcessionCommand
{
    /// <summary>The concession's public id. The route names it; an id in the body is ignored.</summary>
    public Guid ConcessionId { get; init; }

    public DateOnly EffectiveDate { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class RevokeFeeConcessionCommandValidator : AbstractValidator<RevokeFeeConcessionCommand>
{
    public RevokeFeeConcessionCommandValidator()
    {
        RuleFor(c => c.ConcessionId).NotEqual(Guid.Empty);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(FeeConcession.ReasonMaxLength);
    }
}

public class RevokeFeeConcessionCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public RevokeFeeConcessionCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(RevokeFeeConcessionCommand request, CancellationToken cancellationToken)
    {
        var id = await _context.FeeConcessions.ResolveIdAsync(request.ConcessionId, cancellationToken);
        var concession = await _context.FeeConcessions.SingleAsync(c => c.Id == id, cancellationToken);

        await _campusAccess.EnsureCampusAsync(concession.CampusId, ModuleCode.Fees, AccessRight.Approve, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, concession.CampusId, DataLockSection.FeesConcessions, DataLockRules.Today(_clock), cancellationToken);

        if (concession.Status != FeeConcessionStatus.Approved)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.ConcessionId), ValidationMessages.FeeConcessionNotApproved)]);
        }

        // A concession that has not started by the effective date is rejected, not revoked: the entity refuses it (400 here, not 500).
        if (request.EffectiveDate <= concession.ValidFrom)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.EffectiveDate), ValidationMessages.FeeConcessionNotStarted)]);
        }

        var revokedBy = _user.Id ?? throw new ForbiddenAccessException();
        concession.Revoke(revokedBy, request.Reason, request.EffectiveDate, _clock.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
    }
}
