using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.StudentStatusChanges.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentDirectory.Commands.UpdateStudentProfile;

/// <summary>
/// Corrects a student's name and admission form (EDP-30). Needs the Students module and the Edit right on every campus of the
/// student. The date of birth is restricted: changing it also needs the Approve right, which the principal holds. The
/// students' profile period must be open. The audit names the changed fields, never their values.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Edit)]
public record UpdateStudentProfileCommand
{
    /// <summary>The student's person public id.</summary>
    public Guid StudentId { get; init; }

    public string FirstName { get; init; } = string.Empty;

    public string? MiddleName { get; init; }

    public string LastName { get; init; } = string.Empty;

    public string? Phone { get; init; }

    public DateOnly DateOfBirth { get; init; }

    public Gender Gender { get; init; }

    public string FatherName { get; init; } = string.Empty;

    public string Nationality { get; init; } = string.Empty;

    public string Address { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    public string? PreviousSchool { get; init; }

    public string GuardianPhone { get; init; } = string.Empty;
}

public class UpdateStudentProfileCommandValidator : AbstractValidator<UpdateStudentProfileCommand>
{
    public UpdateStudentProfileCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.FirstName).NotEmpty().MaximumLength(UserDetails.NameMaxLength);
        RuleFor(c => c.MiddleName).MaximumLength(UserDetails.NameMaxLength);
        RuleFor(c => c.LastName).NotEmpty().MaximumLength(UserDetails.NameMaxLength);
        RuleFor(c => c.Phone).MaximumLength(ContactRules.PhoneMaxLength)
            .Must(value => string.IsNullOrWhiteSpace(value) || ContactRules.IsValidPhone(value.Trim()))
            .WithMessage(_ => ValidationMessages.PhoneInvalid);
        RuleFor(c => c.Gender).IsInEnum();
        RuleFor(c => c.DateOfBirth)
            .Must(dateOfBirth => dateOfBirth <= DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))
            .WithMessage(_ => ValidationMessages.StudentBirthDateInFuture);
        RuleFor(c => c.FatherName).NotEmpty().MaximumLength(StudentProfile.FatherNameMaxLength);
        RuleFor(c => c.Nationality).NotEmpty().MaximumLength(StudentProfile.NationalityMaxLength);
        RuleFor(c => c.Address).NotEmpty().MaximumLength(StudentProfile.AddressMaxLength);
        RuleFor(c => c.City).NotEmpty().MaximumLength(StudentProfile.CityMaxLength);
        RuleFor(c => c.PreviousSchool).MaximumLength(StudentProfile.PreviousSchoolMaxLength);
        RuleFor(c => c.GuardianPhone).NotEmpty().MaximumLength(ContactRules.PhoneMaxLength)
            .Must(value => !string.IsNullOrWhiteSpace(value) && ContactRules.IsValidPhone(value.Trim()))
            .WithMessage(_ => ValidationMessages.PhoneInvalid);
    }
}

public class UpdateStudentProfileCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _timeProvider;

    public UpdateStudentProfileCommandHandler(
        IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider timeProvider)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    public async Task Handle(UpdateStudentProfileCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var profile = await StudentLeavingAccess.FindStudentAsync(_context, schoolId, request.StudentId, cancellationToken);
        var person = await _context.UserDetails.FirstAsync(u => u.Id == profile.UserDetailsId, cancellationToken);
        var campusIds = await StudentLeavingAccess.EnsureEnrolledCampusesAsync(
            _context, _campusAccess, schoolId, profile, request.StudentId, AccessRight.Edit, cancellationToken);

        if (request.DateOfBirth != profile.DateOfBirth)
        {
            foreach (var campusId in campusIds)
            {
                await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Students, AccessRight.Approve, cancellationToken);
            }

            EnsureDateOfBirthFitsAdmission(request.DateOfBirth, profile.AdmissionDate);
        }

        var today = DataLockRules.Today(_timeProvider);
        foreach (var campusId in campusIds)
        {
            await DataLockRules.EnsureOpenAsync(_context, _timeProvider, campusId, DataLockSection.StudentsProfile, today, cancellationToken);
        }

        var changed = ChangedFields(request, person, profile);
        person.Update(request.FirstName, request.MiddleName, request.LastName, person.UserType, request.Phone);
        profile.Correct(
            new StudentAdmissionDetails(
                request.DateOfBirth, request.Gender, request.FatherName, request.Nationality, request.Address, request.City,
                profile.ClassApplied, request.PreviousSchool, request.GuardianPhone, profile.AdmissionDate),
            today);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.StudentProfileUpdated,
            SecurityAuditOutcome.Success,
            targetType: nameof(StudentProfile),
            targetId: request.StudentId.ToString(),
            details: $"fields={string.Join(',', changed)}");
    }

    private static void EnsureDateOfBirthFitsAdmission(DateOnly dateOfBirth, DateOnly admissionDate)
    {
        if (admissionDate < dateOfBirth)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(UpdateStudentProfileCommand.DateOfBirth), ValidationMessages.StudentAdmissionBeforeBirth)]);
        }

        if (StudentProfile.AgeOn(dateOfBirth, admissionDate) is < StudentProfile.MinimumAgeYears or > StudentProfile.MaximumAgeYears)
        {
            var message = string.Format(CultureInfo.CurrentCulture, ValidationMessages.StudentAgeOutOfRange, StudentProfile.MinimumAgeYears, StudentProfile.MaximumAgeYears);
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(UpdateStudentProfileCommand.DateOfBirth), message)]);
        }
    }

    private static List<string> ChangedFields(UpdateStudentProfileCommand request, UserDetails person, StudentProfile profile)
    {
        (string Name, object? Before, object? After)[] fields =
        [
            ("FirstName", person.FirstName, request.FirstName.Trim()),
            ("MiddleName", person.MiddleName ?? string.Empty, request.MiddleName?.Trim() ?? string.Empty),
            ("LastName", person.LastName, request.LastName.Trim()),
            ("Phone", person.Phone ?? string.Empty, request.Phone?.Trim() ?? string.Empty),
            ("DateOfBirth", profile.DateOfBirth, request.DateOfBirth),
            ("Gender", profile.Gender, request.Gender),
            ("FatherName", profile.FatherName, request.FatherName.Trim()),
            ("Nationality", profile.Nationality, request.Nationality.Trim()),
            ("Address", profile.Address, request.Address.Trim()),
            ("City", profile.City, request.City.Trim()),
            ("PreviousSchool", profile.PreviousSchool ?? string.Empty, request.PreviousSchool?.Trim() ?? string.Empty),
            ("GuardianPhone", profile.GuardianPhone, request.GuardianPhone.Trim()),
        ];
        return fields.Where(f => !Equals(f.Before, f.After)).Select(f => f.Name).ToList();
    }
}
