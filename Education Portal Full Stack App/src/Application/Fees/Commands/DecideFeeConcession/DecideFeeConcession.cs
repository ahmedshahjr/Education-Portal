using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.DecideFeeConcession;

/// <summary>
/// Approves or rejects a pending concession (EDP-40). A reason is mandatory. The proposer cannot decide their own concession
/// (segregation of duties, refused with 403). Needs the Fees module with the Approve right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Approve)]
public record DecideFeeConcessionCommand
{
    /// <summary>The concession's public id. The route names it; an id in the body is ignored.</summary>
    public Guid ConcessionId { get; init; }

    public FeeConcessionDecision Decision { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class DecideFeeConcessionCommandValidator : AbstractValidator<DecideFeeConcessionCommand>
{
    public DecideFeeConcessionCommandValidator()
    {
        RuleFor(c => c.ConcessionId).NotEqual(Guid.Empty);
        RuleFor(c => c.Decision).IsInEnum();
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(FeeConcession.ReasonMaxLength);
    }
}

public class DecideFeeConcessionCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public DecideFeeConcessionCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(DecideFeeConcessionCommand request, CancellationToken cancellationToken)
    {
        var id = await _context.FeeConcessions.ResolveIdAsync(request.ConcessionId, cancellationToken);
        var concession = await _context.FeeConcessions.SingleAsync(c => c.Id == id, cancellationToken);

        await _campusAccess.EnsureCampusAsync(concession.CampusId, ModuleCode.Fees, AccessRight.Approve, cancellationToken);

        var approver = _user.Id ?? throw new ForbiddenAccessException();
        if (string.Equals(approver, concession.ProposedBy, StringComparison.Ordinal))
        {
            throw new ForbiddenAccessException();
        }

        await DataLockRules.EnsureOpenAsync(_context, _clock, concession.CampusId, DataLockSection.FeesConcessions, DataLockRules.Today(_clock), cancellationToken);

        var now = _clock.GetUtcNow();
        if (request.Decision == FeeConcessionDecision.Approve)
        {
            concession.Approve(approver, request.Reason, now);
        }
        else
        {
            concession.Reject(approver, request.Reason, now);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
