using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Identity;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Households.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;

namespace EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;

/// <summary>
/// Admits a student to the current school: the student's name and phone, and the basic fields of a Pakistani school's
/// admission form. The student's person record and the admission form are saved together. Needs the Students module and the Create right.
/// Audited (SEC-LOG-03) with the ids only, never the name or the family's details.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Create)]
public record CreateStudentAdmissionCommand
{
    public string FirstName { get; init; } = string.Empty;

    /// <summary>Optional.</summary>
    public string? MiddleName { get; init; }

    public string LastName { get; init; } = string.Empty;

    /// <summary>The student's own phone, when there is one. Optional.</summary>
    public string? Phone { get; init; }

    public DateOnly DateOfBirth { get; init; }

    public Gender Gender { get; init; }

    public string FatherName { get; init; } = string.Empty;

    public string Nationality { get; init; } = string.Empty;

    public string Address { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    /// <summary>The class applied for, for example <c>Class 5</c>.</summary>
    public string ClassApplied { get; init; } = string.Empty;

    /// <summary>The school the student left. Optional.</summary>
    public string? PreviousSchool { get; init; }

    /// <summary>The parent or guardian's phone number.</summary>
    public string GuardianPhone { get; init; } = string.Empty;

    public DateOnly AdmissionDate { get; init; }

    /// <summary>
    /// The identity document the school's country pack asks for, when the form has one (EDP-27). Optional; given
    /// together with <see cref="IdentityNumber"/>, or not at all.
    /// </summary>
    public IdentityDocumentType? IdentityDocument { get; init; }

    /// <summary>The number of <see cref="IdentityDocument"/>. Encrypted before it is stored, and never returned.</summary>
    public string? IdentityNumber { get; init; }
}

public class CreateStudentAdmissionCommandValidator : AbstractValidator<CreateStudentAdmissionCommand>
{
    public CreateStudentAdmissionCommandValidator(TimeProvider timeProvider)
    {
        // The rules that depend on the date read "today" when the request is checked, not when the validator is built.
        DateOnly Today() => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        RuleFor(c => c.FirstName).NotEmpty().MaximumLength(UserDetails.NameMaxLength);
        RuleFor(c => c.MiddleName).MaximumLength(UserDetails.NameMaxLength);
        RuleFor(c => c.LastName).NotEmpty().MaximumLength(UserDetails.NameMaxLength);
        RuleFor(c => c.Phone).MaximumLength(ContactRules.PhoneMaxLength)
            .Must(value => string.IsNullOrWhiteSpace(value) || ContactRules.IsValidPhone(value.Trim()))
            .WithMessage(_ => ValidationMessages.PhoneInvalid);

        RuleFor(c => c.Gender).IsInEnum();

        RuleFor(c => c.DateOfBirth)
            .Must(dateOfBirth => dateOfBirth <= Today())
            .WithMessage(_ => ValidationMessages.StudentBirthDateInFuture);

        RuleFor(c => c.AdmissionDate)
            .Cascade(CascadeMode.Stop)
            .Must((command, admissionDate) => admissionDate >= command.DateOfBirth)
            .WithMessage(_ => ValidationMessages.StudentAdmissionBeforeBirth)
            .Must(admissionDate => admissionDate <= Today().AddDays(StudentProfile.MaximumAdmissionDaysAhead))
            .WithMessage(_ => string.Format(CultureInfo.CurrentCulture, ValidationMessages.StudentAdmissionTooFarAhead, StudentProfile.MaximumAdmissionDaysAhead));

        // The age is checked only once both dates are in order, so one mistake gives one message.
        RuleFor(c => c.DateOfBirth)
            .Must((command, dateOfBirth) => StudentProfile.AgeOn(dateOfBirth, command.AdmissionDate) is >= StudentProfile.MinimumAgeYears and <= StudentProfile.MaximumAgeYears)
            .When(c => c.AdmissionDate >= c.DateOfBirth)
            .WithMessage(_ => string.Format(CultureInfo.CurrentCulture, ValidationMessages.StudentAgeOutOfRange, StudentProfile.MinimumAgeYears, StudentProfile.MaximumAgeYears));

        RuleFor(c => c.FatherName).NotEmpty().MaximumLength(StudentProfile.FatherNameMaxLength);
        RuleFor(c => c.Nationality).NotEmpty().MaximumLength(StudentProfile.NationalityMaxLength);
        RuleFor(c => c.Address).NotEmpty().MaximumLength(StudentProfile.AddressMaxLength);
        RuleFor(c => c.City).NotEmpty().MaximumLength(StudentProfile.CityMaxLength);
        RuleFor(c => c.ClassApplied).NotEmpty().MaximumLength(StudentProfile.ClassMaxLength);
        RuleFor(c => c.PreviousSchool).MaximumLength(StudentProfile.PreviousSchoolMaxLength);
        RuleFor(c => c.GuardianPhone).NotEmpty().MaximumLength(ContactRules.PhoneMaxLength)
            .Must(value => !string.IsNullOrWhiteSpace(value) && ContactRules.IsValidPhone(value.Trim()))
            .WithMessage(_ => ValidationMessages.PhoneInvalid);

        RuleFor(c => c.IdentityNumber).MaximumLength(IdentityDocumentRules.NumberMaxLength);
        RuleFor(c => c)
            .Must(c => (c.IdentityDocument is null) == string.IsNullOrWhiteSpace(c.IdentityNumber))
            .WithMessage(_ => ValidationMessages.IdentityDocumentRequiresNumber);
    }
}

public class CreateStudentAdmissionCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _timeProvider;
    private readonly IFieldEncryptor _encryptor;
    private readonly SiblingHouseholdFinder _siblings;

    public CreateStudentAdmissionCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, TimeProvider timeProvider, IFieldEncryptor encryptor, SiblingHouseholdFinder siblings)
    {
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
        _timeProvider = timeProvider;
        _encryptor = encryptor;
        _siblings = siblings;
    }

    public async Task<Guid> Handle(CreateStudentAdmissionCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        // The identity number is checked against the school's country pack, then stored encrypted (EDP-27, EDP-4).
        var identity = await IdentityDocumentChecks.CheckAsync(
            _context, schoolId, request.IdentityDocument, request.IdentityNumber, nameof(CreateStudentAdmissionCommand.IdentityNumber), cancellationToken);

        var person = UserDetails.Create(schoolId, request.FirstName, request.MiddleName, request.LastName, UserType.Student, request.Phone);
        var profile = StudentProfile.Create(
            person,
            new StudentAdmissionDetails(
                request.DateOfBirth,
                request.Gender,
                request.FatherName,
                request.Nationality,
                request.Address,
                request.City,
                request.ClassApplied,
                request.PreviousSchool,
                request.GuardianPhone,
                request.AdmissionDate),
            today);

        if (identity is { } document)
        {
            profile.RecordIdentityDocument(document.Type, await _encryptor.EncryptAsync(document.Number, cancellationToken), IdentityNumberMask.Mask(document.Number));
        }

        // A sibling of this school with the same guardian phone brings the student into its household (EDP-31). Nothing is
        // linked when no sibling or several households match, and staff place the student by hand.
        var siblingHouseholds = await _siblings.MatchingHouseholdIdsAsync(request.GuardianPhone, excludeProfileId: null, cancellationToken);
        if (siblingHouseholds is [var householdId])
        {
            var household = await _context.Households.FirstAsync(h => h.Id == householdId, cancellationToken);
            profile.AssignToHousehold(household, SiblingHouseholdFinder.AutoLinkReason);
        }

        // The profile holds the person, so one save writes both or neither.
        _context.StudentProfiles.Add(profile);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.UserDetailsCreated,
            SecurityAuditOutcome.Success,
            targetType: nameof(StudentProfile),
            targetId: profile.Id.ToString(CultureInfo.InvariantCulture));

        return person.PublicId;
    }
}
