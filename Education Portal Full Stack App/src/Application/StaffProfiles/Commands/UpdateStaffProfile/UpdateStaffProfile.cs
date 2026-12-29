using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StaffProfiles.Common;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Commands.UpdateStaffProfile;

/// <summary>
/// Edits a staff profile's contract, dates and the fields of its track (EDP-52). The person, campus, employee code and track
/// never change. Salary, bank account and staff id have their own use cases. Needs the HR &amp; Payroll module and the Edit
/// right on the member's campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Edit)]
public record UpdateStaffProfileCommand : IStaffEmploymentFields
{
    public Guid Id { get; init; }

    /// <summary>The profile's own track. A different track is refused.</summary>
    public StaffTrack Track { get; init; }

    public StaffContractType ContractType { get; init; }

    public DateOnly DateOfBirth { get; init; }

    public DateOnly JoiningDate { get; init; }

    public string? HighestQualification { get; init; }

    public int? MaxWeeklyPeriods { get; init; }

    public bool? SubstituteEligible { get; init; }

    public IReadOnlyList<ClassLevel>? EligibleGradeLevels { get; init; }

    public IReadOnlyList<TeachingSubject>? SubjectSpecialisations { get; init; }

    public NonTeachingDepartment? Department { get; init; }

    public string? Designation { get; init; }

    public ShiftRoster? ShiftRoster { get; init; }

    /// <summary>The number on the attendance device; optional, one person per school.</summary>
    public string? BiometricPin { get; init; }

    /// <summary>Teaching track: optional.</summary>
    public string? Certifications { get; init; }
}

public class UpdateStaffProfileCommandValidator : AbstractValidator<UpdateStaffProfileCommand>
{
    public UpdateStaffProfileCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(c => c.Id).NotEmpty();
        Include(new StaffEmploymentFieldsValidator(timeProvider));
    }
}

public class UpdateStaffProfileCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public UpdateStaffProfileCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task Handle(UpdateStaffProfileCommand request, CancellationToken cancellationToken)
    {
        var profileId = await _context.StaffProfiles.ResolveIdAsync(request.Id, cancellationToken);
        var profile = await _context.StaffProfiles.FirstAsync(s => s.Id == profileId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(profile.CampusId, ModuleCode.HrPayroll, AccessRight.Edit, cancellationToken);

        if (profile.Track != request.Track)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.Track), ValidationMessages.StaffOtherTrackFieldGiven)]);
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        profile.UpdateEmployment(request.ContractType, request.DateOfBirth, request.JoiningDate, today);
        if (profile.Track == StaffTrack.Teaching)
        {
            profile.SetTeachingDetails(
                request.HighestQualification!, request.MaxWeeklyPeriods!.Value, request.SubstituteEligible!.Value,
                request.EligibleGradeLevels?.Distinct().ToList() ?? [],
                request.SubjectSpecialisations?.Distinct().ToList() ?? []);
            profile.SetCertifications(request.Certifications);
        }
        else
        {
            profile.SetNonTeachingDetails(request.Department!.Value, request.Designation!, request.ShiftRoster!.Value);
        }

        await _context.EnsureBiometricPinFreeAsync(request.BiometricPin, profile.Id, cancellationToken);
        profile.SetBiometricPin(request.BiometricPin);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
