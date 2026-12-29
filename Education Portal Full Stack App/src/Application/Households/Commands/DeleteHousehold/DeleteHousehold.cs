using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Households.Commands.DeleteHousehold;

/// <summary>
/// Deletes an empty household (EDP-31). A household with any student in it is refused: staff take the students out first,
/// each with a reason. Another school's household is a 404. Needs the Students module with the Delete right. Recorded by the
/// change audit (ADR-016).
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Delete)]
public record DeleteHouseholdCommand(Guid HouseholdId);

public class DeleteHouseholdCommandValidator : AbstractValidator<DeleteHouseholdCommand>
{
    public DeleteHouseholdCommandValidator()
    {
        RuleFor(c => c.HouseholdId).NotEmpty();
    }
}

public class DeleteHouseholdCommandHandler
{
    private readonly IApplicationDbContext _context;

    public DeleteHouseholdCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task Handle(DeleteHouseholdCommand request, CancellationToken cancellationToken)
    {
        var householdId = await _context.Households.ResolveIdAsync(request.HouseholdId, cancellationToken);
        var household = await _context.Households.SingleAsync(h => h.Id == householdId, cancellationToken);

        if (await HasStudentsAsync(householdId, cancellationToken))
        {
            throw HasStudents(request);
        }

        _context.Households.Remove(household);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A student can be placed in the household after the check; the foreign key then refuses the delete.
            if (await HasStudentsAsync(householdId, cancellationToken))
            {
                throw HasStudents(request);
            }

            throw;
        }
    }

    private Task<bool> HasStudentsAsync(int householdId, CancellationToken cancellationToken) =>
        _context.StudentProfiles.AsNoTracking().AnyAsync(s => s.HouseholdId == householdId, cancellationToken);

    private static EducationPortal.Application.Common.Exceptions.ValidationException HasStudents(DeleteHouseholdCommand request) =>
        new([new ValidationFailure(nameof(request.HouseholdId), ValidationMessages.HouseholdHasStudents)]);
}
