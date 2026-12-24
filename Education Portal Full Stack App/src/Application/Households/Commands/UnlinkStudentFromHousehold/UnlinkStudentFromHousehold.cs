using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Households.Commands.UnlinkStudentFromHousehold;

/// <summary>
/// Takes a student out of a household, with the reason (EDP-31). The household and the student must be of the current school
/// (another school's row is a 404). When the student is not in that household, nothing changes. The student must have an
/// admission form. Needs the Students module with the Edit right. Recorded by the change audit (ADR-016).
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Edit)]
public record UnlinkStudentFromHouseholdCommand
{
    public Guid HouseholdId { get; init; }

    public Guid StudentId { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class UnlinkStudentFromHouseholdCommandValidator : AbstractValidator<UnlinkStudentFromHouseholdCommand>
{
    public UnlinkStudentFromHouseholdCommandValidator()
    {
        RuleFor(c => c.HouseholdId).NotEmpty();
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(StudentProfile.HouseholdLinkReasonMaxLength);
    }
}

public class UnlinkStudentFromHouseholdCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;

    public UnlinkStudentFromHouseholdCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog)
    {
        _context = context;
        _auditLog = auditLog;
    }

    public async Task Handle(UnlinkStudentFromHouseholdCommand request, CancellationToken cancellationToken)
    {
        var householdId = await _context.Households.ResolveIdAsync(request.HouseholdId, cancellationToken);

        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var profile = await _context.StudentProfiles.FirstOrDefaultAsync(s => s.UserDetailsId == studentId, cancellationToken)
            ?? throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.StudentId), ValidationMessages.StudentHasNoAdmissionForm)]);

        if (profile.HouseholdId != householdId)
        {
            return;
        }

        profile.RemoveFromHousehold(request.Reason);
        await _context.SaveChangesAsync(cancellationToken);
        await _auditLog.WriteAsync(
            SecurityAuditEventType.HouseholdStudentUnlinked,
            SecurityAuditOutcome.Success,
            targetType: nameof(StudentProfile),
            details: $"household={request.HouseholdId:D} student={request.StudentId:D}");
    }
}
