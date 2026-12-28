using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;

/// <summary>
/// Records an enquiry that staff took by phone or in person. Online enquiries come from the public form, not from here.
/// Needs the Admissions module and the Create right on the campus. Audited through the entity's audit fields.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Create)]
public record CreateAdmissionEnquiryCommand
{
    public Guid CampusId { get; init; }

    public ClassLevel? Level { get; init; }

    public EnquiryChannel Channel { get; init; }

    /// <summary>The child's date of birth. Required; the child must be 3 to 30 years old on the day of submission (EDP-28).</summary>
    public DateOnly DateOfBirth { get; init; }

    public string ChildName { get; init; } = string.Empty;

    public string ParentName { get; init; } = string.Empty;

    public string Phone { get; init; } = string.Empty;

    public string? Email { get; init; }

    public string? Message { get; init; }
}

public class CreateAdmissionEnquiryCommandValidator : AbstractValidator<CreateAdmissionEnquiryCommand>
{
    public CreateAdmissionEnquiryCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Channel).Must(c => c is EnquiryChannel.Phone or EnquiryChannel.InPerson)
            .WithMessage(_ => ValidationMessages.EnquiryChannelNotRecordedHere);
        RuleFor(c => c.DateOfBirth)
            .NotEqual(default(DateOnly))
            .WithMessage(_ => ValidationMessages.EnquiryDateOfBirthRequired);
        RuleFor(c => c.DateOfBirth)
            .Must(dob => AdmissionEnquiry.IsChildAgeInRange(dob, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime)))
            .WithMessage(_ => ValidationMessages.EnquiryChildAgeOutOfRange)
            .When(c => c.DateOfBirth != default);
        RuleFor(c => c.ChildName).NotEmpty().MaximumLength(AdmissionEnquiry.NameMaxLength);
        RuleFor(c => c.ParentName).NotEmpty().MaximumLength(AdmissionEnquiry.NameMaxLength);
        RuleFor(c => c.Phone).NotEmpty().MaximumLength(ContactRules.PhoneMaxLength);
        RuleFor(c => c.Message).MaximumLength(AdmissionEnquiry.MessageMaxLength);
    }
}

public class CreateAdmissionEnquiryCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public CreateAdmissionEnquiryCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(CreateAdmissionEnquiryCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        var campus = await _context.Campuses.FirstAsync(c => c.Id == campusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campus.Id, ModuleCode.Admissions, AccessRight.Create, cancellationToken);
        await EnquiryPeriod.EnsureOpenAsync(_context, _timeProvider, campus.Id, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, campus.Id, DataLockSection.AdmissionsEnquiries, DataLockRules.Today(_timeProvider), cancellationToken);

        var now = _timeProvider.GetUtcNow();
        await EnquiryIntake.EnsureNoOpenDuplicateAsync(_context, campus.SchoolId, request.Phone, request.ChildName, cancellationToken);
        var code = await EnquiryIntake.NextCodeAsync(_context, campus.SchoolId, now, cancellationToken);

        var enquiry = AdmissionEnquiry.Create(
            campus.SchoolId,
            campus.Id,
            code,
            request.Level,
            request.Channel,
            request.DateOfBirth,
            request.ChildName,
            request.ParentName,
            request.Phone,
            request.Email,
            request.Message,
            consentGivenAt: null,
            now);

        _context.AdmissionEnquiries.Add(enquiry);
        await _context.SaveChangesAsync(cancellationToken);

        return enquiry.PublicId;
    }
}
