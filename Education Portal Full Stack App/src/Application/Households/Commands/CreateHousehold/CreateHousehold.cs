using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Households.Commands.CreateHousehold;

/// <summary>
/// Creates a household of the school (EDP-31). The code is unique within the school. Needs the Students module with the
/// Create right. Recorded by the change audit (ADR-016).
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Create)]
public record CreateHouseholdCommand
{
    public string Code { get; init; } = string.Empty;
}

public class CreateHouseholdCommandValidator : AbstractValidator<CreateHouseholdCommand>
{
    public CreateHouseholdCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(Household.CodeMaxLength);
    }
}

public class CreateHouseholdCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public CreateHouseholdCommandHandler(IApplicationDbContext context, ICurrentTenant tenant)
    {
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(CreateHouseholdCommand request, CancellationToken cancellationToken)
    {
        var household = Household.Create(_tenant.SchoolId, request.Code);

        var taken = await _context.Households.AnyAsync(h => h.Code == household.Code, cancellationToken);
        if (taken)
        {
            throw TakenCode(request);
        }

        _context.Households.Add(household);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Two requests can pass the check at once; the unique index lets only one save. The other is refused cleanly.
            if (await _context.Households.AsNoTracking().AnyAsync(h => h.Code == household.Code, cancellationToken))
            {
                throw TakenCode(request);
            }

            throw;
        }

        return household.PublicId;
    }

    private static EducationPortal.Application.Common.Exceptions.ValidationException TakenCode(CreateHouseholdCommand request) =>
        new([new ValidationFailure(nameof(request.Code), ValidationMessages.HouseholdCodeTaken)]);
}
