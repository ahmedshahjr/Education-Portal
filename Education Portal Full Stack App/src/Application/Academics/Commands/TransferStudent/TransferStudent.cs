using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Academics.Commands.TransferStudent;

/// <summary>
/// Moves an active enrolment to another class offering of the school in the same year (EDP-30). The old enrolment is closed as
/// Transferred and the new one points back to it, so the history stays. The seats move with the student. Needs the Academic
/// setup module with the Edit right, the Edit right on both campuses, and the students' enrolment period must be open.
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Edit)]
public record TransferStudentCommand
{
    public Guid EnrolmentId { get; init; }

    public Guid ClassOfferingId { get; init; }
}

public class TransferStudentCommandValidator : AbstractValidator<TransferStudentCommand>
{
    public TransferStudentCommandValidator()
    {
        RuleFor(c => c.EnrolmentId).NotEmpty();
        RuleFor(c => c.ClassOfferingId).NotEmpty();
    }
}

public class TransferStudentCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public TransferStudentCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(TransferStudentCommand request, CancellationToken cancellationToken)
    {
        var enrolmentId = await _context.Enrolments.ResolveIdAsync(request.EnrolmentId, cancellationToken);
        var enrolment = await _context.Enrolments.FirstAsync(e => e.Id == enrolmentId, cancellationToken);
        var source = await _context.ClassOfferings.FirstAsync(o => o.Id == enrolment.ClassOfferingId, cancellationToken);
        var targetId = await _context.ClassOfferings.ResolveIdAsync(request.ClassOfferingId, cancellationToken);
        var target = await _context.ClassOfferings.FirstAsync(o => o.Id == targetId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(source.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(target.CampusId, cancellationToken);

        var today = DataLockRules.Today(_timeProvider);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, source.CampusId, DataLockSection.StudentsEnrolments, today, cancellationToken);
        if (target.CampusId != source.CampusId)
        {
            await DataLockRules.EnsureOpenAsync(_context, _timeProvider, target.CampusId, DataLockSection.StudentsEnrolments, today, cancellationToken);
        }

        if (!enrolment.IsActive)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.EnrolmentId), ValidationMessages.StudentStatusNotAllowed)]);
        }

        if (target.Id == source.Id)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.ClassOfferingId), ValidationMessages.StudentAlreadyEnrolled)]);
        }

        var alreadyInTarget = await _context.Enrolments.AnyAsync(
            e => e.StudentUserDetailsId == enrolment.StudentUserDetailsId && e.ClassOfferingId == target.Id, cancellationToken);
        if (alreadyInTarget)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.ClassOfferingId), ValidationMessages.StudentAlreadyEnrolled)]);
        }

        if (target.AcademicYear != source.AcademicYear)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.ClassOfferingId), ValidationMessages.TransferSameYearOnly)]);
        }

        if (target.SeatsAvailable <= 0)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.ClassOfferingId), ValidationMessages.PromotionNotEnoughSeats)]);
        }

        var next = enrolment.TransferTo(target.Id);
        source.ReleaseSeat();
        target.ReserveSeat();
        _context.Enrolments.Add(next);
        await _context.SaveChangesAsync(cancellationToken);

        return next.PublicId;
    }
}
