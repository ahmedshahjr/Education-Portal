using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Households.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Households.Commands.AutoLinkSiblings;

/// <summary>
/// Puts a student with no household into the household of a sibling, when a sibling of the same school already has one and
/// the guardian phone matches (EDP-31). Only a single matching household is used: when several match, nothing is linked and
/// the staff member places the student by hand. The student must have an admission form. Needs the Students module with the
/// Edit right, and the change is recorded by the change audit (ADR-016).
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Edit)]
public record AutoLinkSiblingsCommand
{
    public Guid StudentId { get; init; }
}

public class AutoLinkSiblingsCommandValidator : AbstractValidator<AutoLinkSiblingsCommand>
{
    public AutoLinkSiblingsCommandValidator()
    {
        RuleFor(c => c.StudentId).NotEmpty();
    }
}

/// <summary>The outcome: whether the student was linked, and how many households matched the guardian phone.</summary>
public sealed record AutoLinkSiblingsResult(bool Linked, int MatchingHouseholds);

public class AutoLinkSiblingsCommandHandler
{
    /// <summary>The reason written with an automatic link. Staff can change it by placing the student by hand.</summary>
    public const string AutoLinkReason = SiblingHouseholdFinder.AutoLinkReason;

    private readonly IApplicationDbContext _context;
    private readonly SiblingHouseholdFinder _siblings;

    public AutoLinkSiblingsCommandHandler(IApplicationDbContext context, SiblingHouseholdFinder siblings)
    {
        _context = context;
        _siblings = siblings;
    }

    public async Task<AutoLinkSiblingsResult> Handle(AutoLinkSiblingsCommand request, CancellationToken cancellationToken)
    {
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var profile = await _context.StudentProfiles.FirstOrDefaultAsync(s => s.UserDetailsId == studentId, cancellationToken)
            ?? throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.StudentId), ValidationMessages.StudentHasNoAdmissionForm)]);

        if (profile.HouseholdId is not null)
        {
            return new AutoLinkSiblingsResult(Linked: false, MatchingHouseholds: 0);
        }

        var siblingHouseholds = await _siblings.MatchingHouseholdIdsAsync(profile.GuardianPhone, profile.Id, cancellationToken);
        if (siblingHouseholds.Count != 1)
        {
            return new AutoLinkSiblingsResult(Linked: false, MatchingHouseholds: siblingHouseholds.Count);
        }

        var household = await _context.Households.FirstAsync(h => h.Id == siblingHouseholds[0], cancellationToken);
        profile.AssignToHousehold(household, AutoLinkReason);
        await _context.SaveChangesAsync(cancellationToken);
        return new AutoLinkSiblingsResult(Linked: true, MatchingHouseholds: 1);
    }
}
