using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StaffProfiles.Common;

/// <summary>The employment fields that onboarding and editing a staff profile share (EDP-52).</summary>
public interface IStaffEmploymentFields
{
    StaffTrack Track { get; }

    StaffContractType ContractType { get; }

    DateOnly DateOfBirth { get; }

    string? HighestQualification { get; }

    int? MaxWeeklyPeriods { get; }

    bool? SubstituteEligible { get; }

    IReadOnlyList<ClassLevel>? EligibleGradeLevels { get; }

    IReadOnlyList<TeachingSubject>? SubjectSpecialisations { get; }

    NonTeachingDepartment? Department { get; }

    string? Designation { get; }

    ShiftRoster? ShiftRoster { get; }

    string? BiometricPin { get; }

    string? Certifications { get; }
}

/// <summary>The rules of the employment fields: age, and the fields of one track only.</summary>
public class StaffEmploymentFieldsValidator : AbstractValidator<IStaffEmploymentFields>
{
    public StaffEmploymentFieldsValidator(TimeProvider timeProvider)
    {
        // The age rule reads "today" when the request is checked, not when the validator is built.
        DateOnly Today() => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        RuleFor(c => c.Track).IsInEnum();
        RuleFor(c => c.ContractType).IsInEnum();
        RuleFor(c => c.DateOfBirth)
            .Must(dob => dob <= Today().AddYears(-StaffProfile.MinAge))
            .WithMessage(_ => ValidationMessages.StaffTooYoung);

        RuleFor(c => c.BiometricPin)
            .MaximumLength(StaffProfile.BiometricPinMaxLength)
            .Matches("^\\s*[0-9]*\\s*$").WithMessage(_ => ValidationMessages.StaffBiometricPinInvalid);
        RuleFor(c => c.Certifications).MaximumLength(StaffProfile.CertificationsMaxLength);

        When(c => c.Track == StaffTrack.Teaching, () =>
        {
            RuleFor(c => c.HighestQualification)
                .NotEmpty().WithMessage(_ => ValidationMessages.StaffTeachingFieldsRequired)
                .MaximumLength(StaffProfile.QualificationMaxLength);
            RuleFor(c => c.MaxWeeklyPeriods)
                .NotNull().WithMessage(_ => ValidationMessages.StaffTeachingFieldsRequired)
                .InclusiveBetween(StaffProfile.MinWeeklyPeriodLimit, StaffProfile.MaxWeeklyPeriodLimit)
                .WithMessage(_ => ValidationMessages.StaffWeeklyPeriodsOutOfRange)
                .When(c => c.MaxWeeklyPeriods is not null);
            RuleFor(c => c.SubstituteEligible).NotNull().WithMessage(_ => ValidationMessages.StaffTeachingFieldsRequired);
            RuleForEach(c => c.EligibleGradeLevels).IsInEnum();
            RuleForEach(c => c.SubjectSpecialisations).IsInEnum();
            RuleFor(c => c.Department).Null().WithMessage(_ => ValidationMessages.StaffOtherTrackFieldGiven);
            RuleFor(c => c.Designation).Null().WithMessage(_ => ValidationMessages.StaffOtherTrackFieldGiven);
            RuleFor(c => c.ShiftRoster).Null().WithMessage(_ => ValidationMessages.StaffOtherTrackFieldGiven);
        });

        When(c => c.Track == StaffTrack.NonTeaching, () =>
        {
            RuleFor(c => c.Department)
                .NotNull().WithMessage(_ => ValidationMessages.StaffNonTeachingFieldsRequired)
                .IsInEnum().When(c => c.Department is not null);
            RuleFor(c => c.Designation)
                .NotEmpty().WithMessage(_ => ValidationMessages.StaffNonTeachingFieldsRequired)
                .MaximumLength(StaffProfile.DesignationMaxLength);
            RuleFor(c => c.ShiftRoster)
                .NotNull().WithMessage(_ => ValidationMessages.StaffNonTeachingFieldsRequired)
                .IsInEnum().When(c => c.ShiftRoster is not null);
            RuleFor(c => c.Certifications).Null().WithMessage(_ => ValidationMessages.StaffOtherTrackFieldGiven);
            RuleFor(c => c.HighestQualification).Null().WithMessage(_ => ValidationMessages.StaffOtherTrackFieldGiven);
            RuleFor(c => c.MaxWeeklyPeriods).Null().WithMessage(_ => ValidationMessages.StaffOtherTrackFieldGiven);
            RuleFor(c => c.SubstituteEligible).Null().WithMessage(_ => ValidationMessages.StaffOtherTrackFieldGiven);
            RuleFor(c => c.EligibleGradeLevels).Must(levels => levels is null || levels.Count == 0).WithMessage(_ => ValidationMessages.StaffOtherTrackFieldGiven);
            RuleFor(c => c.SubjectSpecialisations).Must(subjects => subjects is null || subjects.Count == 0).WithMessage(_ => ValidationMessages.StaffOtherTrackFieldGiven);
        });
    }
}
