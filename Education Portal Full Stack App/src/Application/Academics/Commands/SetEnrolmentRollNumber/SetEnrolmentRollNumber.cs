using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Academics.Commands.SetEnrolmentRollNumber;

/// <summary>
/// Sets or clears a student's roll number in one class (EDP-61). The roll number is optional and unique within the class. Needs the
/// Academic setup module and the Edit right on the class's campus.
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Edit)]
public record SetEnrolmentRollNumberCommand
{
    public Guid EnrolmentId { get; init; }

    /// <summary>The roll number, up to 20 characters. Blank or null clears it.</summary>
    public string? RollNumber { get; init; }
}

public class SetEnrolmentRollNumberCommandValidator : AbstractValidator<SetEnrolmentRollNumberCommand>
{
    public SetEnrolmentRollNumberCommandValidator()
    {
        RuleFor(c => c.EnrolmentId).NotEmpty();
        RuleFor(c => c.RollNumber)
            .MaximumLength(Enrolment.RollNumberMaxLength)
            .When(c => c.RollNumber is not null);
    }
}

public class SetEnrolmentRollNumberCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public SetEnrolmentRollNumberCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task Handle(SetEnrolmentRollNumberCommand request, CancellationToken cancellationToken)
    {
        var enrolmentId = await _context.Enrolments.ResolveIdAsync(request.EnrolmentId, cancellationToken);
        var enrolment = await _context.Enrolments.SingleAsync(e => e.Id == enrolmentId, cancellationToken);
        var campusId = await _context.ClassOfferings
            .Where(o => o.Id == enrolment.ClassOfferingId)
            .Select(o => o.CampusId)
            .SingleAsync(cancellationToken);

        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.AcademicSetup, AccessRight.Edit, cancellationToken);

        enrolment.AssignRollNumber(request.RollNumber);
        if (enrolment.RollNumber is not null)
        {
            var taken = await _context.Enrolments.AnyAsync(
                e => e.ClassOfferingId == enrolment.ClassOfferingId && e.Id != enrolment.Id && e.RollNumber == enrolment.RollNumber,
                cancellationToken);
            if (taken)
            {
                throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                    [new ValidationFailure(nameof(request.RollNumber), ValidationMessages.RollNumberTaken)]);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
