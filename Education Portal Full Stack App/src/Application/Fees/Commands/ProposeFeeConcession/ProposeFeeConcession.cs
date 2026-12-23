using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.ProposeFeeConcession;

/// <summary>
/// Proposes a concession or scholarship for a student (EDP-40). It stays pending until another approver decides it. Needs the
/// Fees module with the Create right on the campus and an open FeesConcessions period.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Create)]
public record ProposeFeeConcessionCommand
{
    /// <summary>The student's person public id.</summary>
    public Guid StudentId { get; init; }

    public Guid CampusId { get; init; }

    public FeeConcessionKind Kind { get; init; }

    public FeeDiscountType DiscountType { get; init; }

    public decimal Value { get; init; }

    public DateOnly ValidFrom { get; init; }

    public DateOnly ValidTo { get; init; }

    /// <summary>The academic year the concession is for, such as 2026-27.</summary>
    public string AcademicYear { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;

    /// <summary>The fee heads the concession applies to (public ids of this school's heads). Empty means every fee head.</summary>
    public IReadOnlyList<Guid> FeeHeadIds { get; init; } = [];
}

public class ProposeFeeConcessionCommandValidator : AbstractValidator<ProposeFeeConcessionCommand>
{
    public ProposeFeeConcessionCommandValidator()
    {
        RuleFor(c => c.StudentId).NotEqual(Guid.Empty);
        RuleFor(c => c.CampusId).NotEqual(Guid.Empty);
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.DiscountType).IsInEnum();
        RuleFor(c => c.Value).GreaterThan(0);
        RuleFor(c => c.Value).LessThanOrEqualTo(100).When(c => c.DiscountType == FeeDiscountType.Percent);
        RuleFor(c => c.ValidTo).GreaterThanOrEqualTo(c => c.ValidFrom);
        RuleFor(c => c.AcademicYear).NotEmpty().MaximumLength(FeeConcession.AcademicYearMaxLength);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(FeeConcession.ReasonMaxLength);
        RuleFor(c => c.FeeHeadIds).Must(ids => ids.All(id => id != Guid.Empty) && ids.Distinct().Count() == ids.Count)
            .WithMessage(_ => ValidationMessages.FeeConcessionHeadsRepeated);
    }
}

public class ProposeFeeConcessionCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public ProposeFeeConcessionCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _user = user;
        _clock = clock;
    }

    public async Task<Guid> Handle(ProposeFeeConcessionCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Fees, AccessRight.Create, cancellationToken);

        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var isStudent = await _context.StudentProfiles.AnyAsync(s => s.UserDetailsId == studentId, cancellationToken);
        if (!isStudent)
        {
            throw new NotFoundException(request.StudentId.ToString(), nameof(StudentProfile));
        }

        await DataLockRules.EnsureOpenAsync(_context, _clock, campusId, DataLockSection.FeesConcessions, DataLockRules.Today(_clock), cancellationToken);

        // A head of another school is not found (the tenant filter), so it cannot be named.
        var feeHeadIds = new List<int>(request.FeeHeadIds.Count);
        foreach (var feeHeadPublicId in request.FeeHeadIds)
        {
            feeHeadIds.Add(await _context.FeeHeads.ResolveIdAsync(feeHeadPublicId, cancellationToken));
        }

        var proposedBy = _user.Id ?? throw new ForbiddenAccessException();
        var concession = FeeConcession.Propose(
            _tenant.SchoolId,
            campusId,
            studentId,
            request.Kind,
            request.DiscountType,
            request.Value,
            request.ValidFrom,
            request.ValidTo,
            request.AcademicYear.Trim(),
            request.Reason,
            feeHeadIds,
            proposedBy);

        _context.FeeConcessions.Add(concession);
        await _context.SaveChangesAsync(cancellationToken);
        return concession.PublicId;
    }
}
