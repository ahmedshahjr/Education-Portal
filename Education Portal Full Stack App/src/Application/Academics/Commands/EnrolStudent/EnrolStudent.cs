using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Academics.Commands.EnrolStudent;

/// <summary>
/// Enrols a student of the school in a class offering, once, and in one class per academic year (EDP-30). Needs the Academic
/// setup module, the Create right on the class's campus, and the students' enrolment period must be open.
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Create)]
public record EnrolStudentCommand
{
    public Guid StudentId { get; init; }

    public Guid ClassOfferingId { get; init; }
}

public class EnrolStudentCommandValidator : AbstractValidator<EnrolStudentCommand>
{
    public EnrolStudentCommandValidator()
    {
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.ClassOfferingId).NotEmpty();
    }
}

public class EnrolStudentCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public EnrolStudentCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(EnrolStudentCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var classOfferingId = await _context.ClassOfferings.ResolveIdAsync(request.ClassOfferingId, cancellationToken);

        var offering = await _context.ClassOfferings.AsNoTracking().FirstAsync(o => o.Id == classOfferingId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(offering.CampusId, cancellationToken);
        await DataLockRules.EnsureOpenAsync(
            _context, _timeProvider, offering.CampusId, DataLockSection.StudentsEnrolments, DataLockRules.Today(_timeProvider), cancellationToken);

        var studentType = await _context.UserDetails.Where(u => u.Id == studentId).Select(u => u.UserType).SingleAsync(cancellationToken);
        if (studentType != UserType.Student)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.StudentId), ValidationMessages.StudentIsNotStudent)]);
        }

        var alreadyEnrolled = await _context.Enrolments.AnyAsync(
            e => e.StudentUserDetailsId == studentId && e.ClassOfferingId == classOfferingId, cancellationToken);
        if (alreadyEnrolled)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.StudentId), ValidationMessages.StudentAlreadyEnrolled)]);
        }

        // A graduated enrolment is terminal (EDP-38): the student cannot be enrolled again.
        var graduated = await _context.Enrolments.AnyAsync(
            e => e.StudentUserDetailsId == studentId && e.Status == EnrolmentStatus.Graduated, cancellationToken);
        if (graduated)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.StudentId), ValidationMessages.StudentStatusNotAllowed)]);
        }

        var inAnotherClassOfTheYear = await _context.Enrolments
            .Where(e => e.StudentUserDetailsId == studentId && e.Status == EnrolmentStatus.Active)
            .Join(_context.ClassOfferings, e => e.ClassOfferingId, o => o.Id, (e, o) => o.AcademicYear)
            .AnyAsync(year => year == offering.AcademicYear, cancellationToken);
        if (inAnotherClassOfTheYear)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.StudentId), ValidationMessages.StudentAlreadyInYear)]);
        }

        var enrolment = Domain.Entities.Enrolment.Create(schoolId, studentId, classOfferingId);
        _context.Enrolments.Add(enrolment);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Two requests can pass the check at once; the unique index lets only one save. The other is refused cleanly.
            if (await _context.Enrolments.AsNoTracking().AnyAsync(
                    e => e.StudentUserDetailsId == studentId && e.ClassOfferingId == classOfferingId, cancellationToken))
            {
                throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                    [new ValidationFailure(nameof(request.StudentId), ValidationMessages.StudentAlreadyEnrolled)]);
            }

            throw;
        }

        return enrolment.PublicId;
    }
}
