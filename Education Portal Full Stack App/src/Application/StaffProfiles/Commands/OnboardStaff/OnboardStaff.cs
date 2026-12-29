using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StaffProfiles.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;

/// <summary>
/// Onboards a person of the school as staff on one track (EDP-52): a teaching profile or a non-teaching profile, never both.
/// The person is a teacher, a principal or other staff, and has no staff profile yet. The employee code is generated from the
/// campus code. Needs the HR &amp; Payroll module and the Create right, on the campus. Recorded by the change audit (ADR-016).
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Create)]
public record OnboardStaffCommand : IStaffEmploymentFields
{
    /// <summary>The person (a teacher, a principal or other staff) being onboarded.</summary>
    public Guid UserDetailsId { get; init; }

    /// <summary>The primary campus of the staff member.</summary>
    public Guid CampusId { get; init; }

    public StaffTrack Track { get; init; }

    public StaffContractType ContractType { get; init; }

    public DateOnly DateOfBirth { get; init; }

    public DateOnly JoiningDate { get; init; }

    /// <summary>Teaching track: required.</summary>
    public string? HighestQualification { get; init; }

    /// <summary>Teaching track: required, 1 to 45.</summary>
    public int? MaxWeeklyPeriods { get; init; }

    /// <summary>Teaching track: required.</summary>
    public bool? SubstituteEligible { get; init; }

    /// <summary>The grade levels a teacher may be assigned to. Optional; teaching profiles only.</summary>
    public IReadOnlyList<ClassLevel>? EligibleGradeLevels { get; init; }

    /// <summary>The subjects a teacher specialises in, chosen from the fixed catalogue. Optional; teaching profiles only.</summary>
    public IReadOnlyList<TeachingSubject>? SubjectSpecialisations { get; init; }

    /// <summary>Non-teaching track: required.</summary>
    public NonTeachingDepartment? Department { get; init; }

    /// <summary>Non-teaching track: required.</summary>
    public string? Designation { get; init; }

    /// <summary>Non-teaching track: required.</summary>
    public ShiftRoster? ShiftRoster { get; init; }

    /// <summary>The number on the attendance device; optional, one person per school.</summary>
    public string? BiometricPin { get; init; }

    /// <summary>Teaching track: optional.</summary>
    public string? Certifications { get; init; }
}

public class OnboardStaffCommandValidator : AbstractValidator<OnboardStaffCommand>
{
    public OnboardStaffCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(c => c.UserDetailsId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        Include(new StaffEmploymentFieldsValidator(timeProvider));
    }
}

public class OnboardStaffCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _timeProvider;

    public OnboardStaffCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant, TimeProvider timeProvider)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(OnboardStaffCommand request, CancellationToken cancellationToken)
    {
        var personId = await _context.UserDetails.ResolveIdAsync(request.UserDetailsId, cancellationToken);
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);

        var person = await _context.UserDetails.AsNoTracking().FirstAsync(u => u.Id == personId, cancellationToken);
        if (person.UserType is UserType.Student or UserType.Parent)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.UserDetailsId), ValidationMessages.StaffPersonIsNotStaff)]);
        }

        var onboarded = await _context.StaffProfiles.AnyAsync(s => s.UserDetailsId == personId, cancellationToken);
        if (onboarded)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.UserDetailsId), ValidationMessages.StaffPersonAlreadyOnboarded)]);
        }

        var campus = await _context.Campuses.AsNoTracking().FirstAsync(c => c.Id == campusId, cancellationToken);
        var sequence = await _context.StaffProfiles.CountAsync(s => s.CampusId == campusId, cancellationToken) + 1;
        var employeeCode = $"EMP-{campus.Code}-{sequence:D4}";
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        var profile = request.Track == StaffTrack.Teaching
            ? StaffProfile.CreateTeaching(
                _tenant.SchoolId, personId, campusId, employeeCode, request.ContractType, request.DateOfBirth, request.JoiningDate, today,
                request.HighestQualification!, request.MaxWeeklyPeriods!.Value, request.SubstituteEligible!.Value,
                request.EligibleGradeLevels?.Distinct().ToList(),
                request.SubjectSpecialisations?.Distinct().ToList())
            : StaffProfile.CreateNonTeaching(
                _tenant.SchoolId, personId, campusId, employeeCode, request.ContractType, request.DateOfBirth, request.JoiningDate, today,
                request.Department!.Value, request.Designation!, request.ShiftRoster!.Value);

        await _context.EnsureBiometricPinFreeAsync(request.BiometricPin, null, cancellationToken);
        profile.SetBiometricPin(request.BiometricPin);
        if (profile.Track == StaffTrack.Teaching)
        {
            profile.SetCertifications(request.Certifications);
        }

        _context.StaffProfiles.Add(profile);
        await _context.SaveChangesAsync(cancellationToken);
        return profile.PublicId;
    }
}
