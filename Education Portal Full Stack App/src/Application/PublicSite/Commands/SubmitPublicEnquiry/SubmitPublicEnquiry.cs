using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Application.PublicSite.Commands.SubmitPublicEnquiry;

/// <summary>
/// The "Apply now" form on a school's public page. Anonymous, so the visitor needs no account; the school is the one on the
/// request's domain and the campus must belong to it. Consent is required and recorded with the enquiry (SEC-PII-01).
/// It refuses unless the school has published its page, so a draft school reads as not found.
/// </summary>
public record SubmitPublicEnquiryCommand
{
    /// <summary>The campus the child applies to, by its public id from the public page.</summary>
    public Guid CampusId { get; init; }

    public ClassLevel? Level { get; init; }

    /// <summary>The child's date of birth. Required; the child must be 3 to 30 years old on the day the form is sent (EDP-28).</summary>
    public DateOnly DateOfBirth { get; init; }

    public string ChildName { get; init; } = string.Empty;

    public string ParentName { get; init; } = string.Empty;

    public string Phone { get; init; } = string.Empty;

    public string? Email { get; init; }

    public string? Message { get; init; }

    /// <summary>The visitor ticked the privacy and data consent box.</summary>
    public bool ConsentAccepted { get; init; }
}

public class SubmitPublicEnquiryCommandValidator : AbstractValidator<SubmitPublicEnquiryCommand>
{
    public SubmitPublicEnquiryCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Level).Must(l => l is null || Enum.IsDefined(l.Value));
        RuleFor(c => c.DateOfBirth)
            .NotEqual(default(DateOnly))
            .WithMessage(_ => ValidationMessages.EnquiryDateOfBirthRequired);
        RuleFor(c => c.DateOfBirth)
            .Must(dob => AdmissionEnquiry.IsChildAgeInRange(dob, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime)))
            .WithMessage(_ => ValidationMessages.EnquiryChildAgeOutOfRange)
            .When(c => c.DateOfBirth != default);
        RuleFor(c => c.ChildName).NotEmpty().MaximumLength(AdmissionEnquiry.NameMaxLength);
        RuleFor(c => c.ParentName).NotEmpty().MaximumLength(AdmissionEnquiry.NameMaxLength);
        RuleFor(c => c.Phone)
            .NotEmpty()
            .MaximumLength(ContactRules.PhoneMaxLength)
            .Must(ContactRules.IsValidPhone);
        RuleFor(c => c.Email)
            .Must(e => string.IsNullOrWhiteSpace(e) || ContactRules.IsValidEmail(e.Trim()))
            .WithMessage(_ => ValidationMessages.EmailInvalid);
        RuleFor(c => c.Message).MaximumLength(AdmissionEnquiry.MessageMaxLength);
        RuleFor(c => c.ConsentAccepted)
            .Must(accepted => accepted)
            .WithMessage(_ => ValidationMessages.PublicEnquiryConsentRequired);
    }
}

public class SubmitPublicEnquiryCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, IModuleAccess modules, TimeProvider timeProvider)
{
    /// <summary>Records the enquiry on the host's school and returns its reference (public id).</summary>
    public async Task<Guid> Handle(SubmitPublicEnquiryCommand request, CancellationToken cancellationToken)
    {
        if (!tenant.IsResolved)
        {
            throw new NotFoundException("host", nameof(School));
        }

        var schoolId = tenant.SchoolId;

        var published = await context.SchoolProfiles
            .AnyAsync(p => p.SchoolId == schoolId && p.IsPublished, cancellationToken);
        if (!published)
        {
            throw new NotFoundException(schoolId.ToString(), nameof(SchoolProfile));
        }

        // The campus filter keeps another school's campus out: it is "not found" (SEC-AUTHZ-03).
        var campusId = await context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        var campus = await context.Campuses.FirstAsync(c => c.Id == campusId, cancellationToken);

        // The form belongs to the Admissions module: while it is off for the school, nothing is recorded (AGENTS.md section 2).
        if (!await modules.HasModuleAsync(schoolId, ModuleCode.Admissions, campus.Id, cancellationToken))
        {
            throw new ForbiddenAccessException();
        }

        var now = timeProvider.GetUtcNow();
        await EnquiryIntake.EnsureNoOpenDuplicateAsync(context, schoolId, request.Phone, request.ChildName, cancellationToken);
        var code = await EnquiryIntake.NextCodeAsync(context, schoolId, now, cancellationToken);

        var enquiry = AdmissionEnquiry.Create(
            campus.SchoolId,
            campus.Id,
            code,
            request.Level,
            EnquiryChannel.Online,
            request.DateOfBirth,
            request.ChildName,
            request.ParentName,
            request.Phone,
            string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            request.Message,
            consentGivenAt: now,
            now);

        context.AdmissionEnquiries.Add(enquiry);
        await context.SaveChangesAsync(cancellationToken);

        return enquiry.PublicId;
    }
}
