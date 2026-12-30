using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.CountryPacks.Commands.AddClearanceRequirement;

/// <summary>Adds a clearance a country pack requires (EDP-53). Master tenant administrators only; audited (SEC-LOG-03).</summary>
[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record AddClearanceRequirementCommand
{
    public string Code { get; init; } = string.Empty;

    public ClearanceType Type { get; init; }

    public StaffTrack? Track { get; init; }

    public NonTeachingDepartment? Department { get; init; }
}

public class AddClearanceRequirementCommandValidator : AbstractValidator<AddClearanceRequirementCommand>
{
    public AddClearanceRequirementCommandValidator(IApplicationDbContext context)
    {
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.Track).IsInEnum();
        RuleFor(c => c.Department).IsInEnum();
        RuleFor(c => c.Department)
            .Null()
            .When(c => c.Track != StaffTrack.NonTeaching)
            .WithMessage(_ => ValidationMessages.ClearanceDepartmentNeedsNonTeaching);
        RuleFor(c => c)
            .MustAsync(async (command, cancellationToken) => !await context.CountryClearanceRequirements.AnyAsync(
                r => r.PackCode == command.Code.ToUpperInvariant() && r.Type == command.Type && r.Track == command.Track && r.Department == command.Department,
                cancellationToken))
            .OverridePropertyName(nameof(AddClearanceRequirementCommand.Type))
            .WithMessage(_ => ValidationMessages.ClearanceRequirementExists);
    }
}

public class AddClearanceRequirementCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog)
{
    public async Task<Guid> Handle(AddClearanceRequirementCommand request, CancellationToken cancellationToken)
    {
        var code = await CountryPackLookup.RequireCodeAsync(context, request.Code, cancellationToken);
        var requirement = CountryClearanceRequirement.Create(code, request.Type, request.Track, request.Department);

        context.CountryClearanceRequirements.Add(requirement);
        await context.SaveChangesAsync(cancellationToken);

        await auditLog.WriteAsync(
            SecurityAuditEventType.ClearanceRequirementChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(CountryClearanceRequirement),
            targetId: requirement.Id.ToString(CultureInfo.InvariantCulture));

        return requirement.PublicId;
    }
}
