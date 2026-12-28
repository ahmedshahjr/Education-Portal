using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Parents.Commands.SetGuardianAuthority;

/// <summary>
/// Sets the four authority flags of a guardian for one of their linked students (EDP-31): legal custody, campus pickup,
/// academic notices and financial notices. Every active student must keep at least one guardian with legal custody and
/// one who receives financial notices, so a change that removes the last of either is refused. Needs the Students module.
/// Recorded by the change audit (ADR-016).
/// </summary>
[Authorize(Roles = Roles.Administrator, Module = ModuleCode.Students)]
public record SetGuardianAuthorityCommand
{
    public Guid ParentId { get; init; }

    public Guid StudentId { get; init; }

    public bool HasLegalCustody { get; init; }

    public bool CanCollectStudent { get; init; }

    public bool ReceivesAcademicNotices { get; init; }

    public bool ReceivesFinancialNotices { get; init; }
}

public class SetGuardianAuthorityCommandValidator : AbstractValidator<SetGuardianAuthorityCommand>
{
    public SetGuardianAuthorityCommandValidator()
    {
        RuleFor(c => c.ParentId).NotEmpty();
        RuleFor(c => c.StudentId).NotEmpty().NotEqual(c => c.ParentId);
    }
}

public class SetGuardianAuthorityCommandHandler
{
    private readonly IApplicationDbContext _context;

    public SetGuardianAuthorityCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task Handle(SetGuardianAuthorityCommand request, CancellationToken cancellationToken)
    {
        var parentId = await _context.UserDetails.ResolveIdAsync(request.ParentId, cancellationToken);
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);

        var link = await _context.ParentStudents.FirstOrDefaultAsync(
            l => l.ParentUserDetailsId == parentId && l.StudentUserDetailsId == studentId, cancellationToken)
            ?? throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.ParentId), ValidationMessages.GuardianNotLinked)]);

        var authority = new GuardianAuthority(
            request.HasLegalCustody,
            request.CanCollectStudent,
            request.ReceivesAcademicNotices,
            request.ReceivesFinancialNotices);

        var losesCustody = link.HasLegalCustody && !authority.HasLegalCustody;
        var losesFinancialNotices = link.ReceivesFinancialNotices && !authority.ReceivesFinancialNotices;

        if (losesCustody || losesFinancialNotices)
        {
            // The guardians of the student after this change: the other links as stored, and this link with its new flags.
            var others = await _context.ParentStudents
                .AsNoTracking()
                .Where(l => l.StudentUserDetailsId == studentId && l.Id != link.Id)
                .Select(l => new { l.HasLegalCustody, l.ReceivesFinancialNotices })
                .ToListAsync(cancellationToken);

            if (losesCustody && !others.Any(o => o.HasLegalCustody))
            {
                throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                    [new ValidationFailure(nameof(request.HasLegalCustody), ValidationMessages.GuardianCustodyRequired)]);
            }

            if (losesFinancialNotices && !others.Any(o => o.ReceivesFinancialNotices))
            {
                throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                    [new ValidationFailure(nameof(request.ReceivesFinancialNotices), ValidationMessages.GuardianFinancialNoticesRequired)]);
            }
        }

        link.SetAuthority(authority);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
