using System.Globalization;
using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Households.Common;
using EducationPortal.Domain.ValueObjects;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Commands.ApproveAndEnrolEnquiry;

/// <summary>
/// Approves an enquiry and enrols the child in a class offering of the enquiry's campus (EDP-29). It creates the student's
/// person record, the enrolment and takes one seat, and marks the enquiry Enrolled, all in one transaction. Needs the
/// Admissions module with the Approve right and the Students module with the Create right on the enquiry's campus.
/// </summary>
/// <remarks>
/// Idempotent: an enquiry that is already Enrolled returns its student's public id and creates nothing. Two approvals at
/// once: the second save fails on a concurrency token or on the unique admission number, and the second call then answers
/// with the student the first one created.
/// </remarks>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Approve)]
public record ApproveAndEnrolEnquiryCommand
{
    public Guid EnquiryId { get; init; }

    public Guid ClassOfferingId { get; init; }

    public string FirstName { get; init; } = string.Empty;

    /// <summary>Optional.</summary>
    public string? MiddleName { get; init; }

    public string LastName { get; init; } = string.Empty;

    /// <summary>
    /// The date by which the child's missing non-critical documents must arrive. Required when a non-critical checklist
    /// document is missing; the child is then enrolled as provisional (EDP-29). Ignored when nothing is missing.
    /// </summary>
    public DateOnly? ProvisionalUntil { get; init; }

    // The admission form (EDP-29): the child's student profile is created with the enrolment, so the household can link the child.
    public DateOnly DateOfBirth { get; init; }
    public Gender Gender { get; init; }
    public string FatherName { get; init; } = string.Empty;
    public string Nationality { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    /// <summary>Optional.</summary>
    public string? PreviousSchool { get; init; }
    public string GuardianPhone { get; init; } = string.Empty;
}

public class ApproveAndEnrolEnquiryCommandValidator : AbstractValidator<ApproveAndEnrolEnquiryCommand>
{
    public ApproveAndEnrolEnquiryCommandValidator(TimeProvider timeProvider)
    {
        DateOnly Today() => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        RuleFor(c => c.EnquiryId).NotEmpty();
        RuleFor(c => c.ClassOfferingId).NotEmpty();
        RuleFor(c => c.FirstName).NotEmpty().MaximumLength(UserDetails.NameMaxLength);
        RuleFor(c => c.MiddleName).MaximumLength(UserDetails.NameMaxLength);
        RuleFor(c => c.LastName).NotEmpty().MaximumLength(UserDetails.NameMaxLength);
        RuleFor(c => c.Gender).IsInEnum();
        RuleFor(c => c.DateOfBirth)
            .Must(dateOfBirth => dateOfBirth <= Today())
            .WithMessage(_ => ValidationMessages.StudentBirthDateInFuture);
        RuleFor(c => c.DateOfBirth)
            .Must(dateOfBirth => StudentProfile.AgeOn(dateOfBirth, Today()) is >= StudentProfile.MinimumAgeYears and <= StudentProfile.MaximumAgeYears)
            .When(c => c.DateOfBirth <= Today())
            .WithMessage(_ => string.Format(CultureInfo.CurrentCulture, ValidationMessages.StudentAgeOutOfRange, StudentProfile.MinimumAgeYears, StudentProfile.MaximumAgeYears));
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

public class ApproveAndEnrolEnquiryCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _timeProvider;
    private readonly AdmissionHouseholdPlacer _households;
    private readonly GuardianLinker _guardians;

    public ApproveAndEnrolEnquiryCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        ICurrentTenant tenant,
        ISecurityAuditLog auditLog,
        TimeProvider timeProvider,
        AdmissionHouseholdPlacer households,
        GuardianLinker guardians)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
        _households = households;
        _guardians = guardians;
    }

    public async Task<Guid> Handle(ApproveAndEnrolEnquiryCommand request, CancellationToken cancellationToken)
    {
        // Looked up through the tenant-filtered queries, so another school's enquiry or class is a 404.
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.FirstAsync(e => e.Id == enquiryId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Admissions, AccessRight.Approve, cancellationToken);
        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Students, AccessRight.Create, cancellationToken);

        // Repeat calls, and the second of two concurrent calls, get the student the first one created.
        if (enquiry.Status == EnquiryStatus.Enrolled && enquiry.EnrolledUserDetailsId is { } enrolledId)
        {
            return await StudentPublicIdAsync(enrolledId, cancellationToken);
        }

        if (AdmissionEnquiry.IsFinal(enquiry.Status))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.EnquiryId), ValidationMessages.EnquiryClosedCannotEnrol)]);
        }

        // A closed period stops the decision and the joining of students, as it does for every other entry in the period.
        var today = DataLockRules.Today(_timeProvider);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, enquiry.CampusId, DataLockSection.AdmissionsDecisions, today, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, enquiry.CampusId, DataLockSection.StudentsJoining, today, cancellationToken);

        var classOfferingId = await _context.ClassOfferings.ResolveIdAsync(request.ClassOfferingId, cancellationToken);
        var offering = await _context.ClassOfferings.FirstOrDefaultAsync(
            o => o.Id == classOfferingId && o.CampusId == enquiry.CampusId, cancellationToken)
            ?? throw new NotFoundException(request.ClassOfferingId.ToString(), nameof(ClassOffering));

        if (offering.SeatsAvailable <= 0)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.ClassOfferingId), ValidationMessages.SectionFull)]);
        }

        // The school's checklist (EDP-29): a missing critical document refuses the enrolment; a missing non-critical one makes it provisional.
        var checklist = await _context.SchoolDocuments.AsNoTracking().ToListAsync(cancellationToken);
        var received = (await _context.EnquiryDocuments.AsNoTracking()
            .Where(r => r.EnquiryId == enquiry.Id)
            .Select(r => r.SchoolDocumentId)
            .ToListAsync(cancellationToken)).ToHashSet();
        var missing = AdmissionDocumentRules.MissingFrom(checklist, received);
        if (missing.Any(d => d.IsCritical))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.EnquiryId), ValidationMessages.CriticalDocumentMissing)]);
        }

        var provisional = missing.Count > 0;
        if (provisional)
        {
            var until = request.ProvisionalUntil;
            if (until is null)
            {
                throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.ProvisionalUntil), ValidationMessages.ProvisionalDeadlineRequired)]);
            }

            if (until.Value <= today)
            {
                throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.ProvisionalUntil), ValidationMessages.ProvisionalDeadlineInPast)]);
            }
        }

        var schoolId = _tenant.SchoolId;
        var now = _timeProvider.GetUtcNow();
        string? admissionNumber = null;

        try
        {
            var studentPublicId = await _context.ExecuteInTransactionAsync(async ct =>
            {
                var student = UserDetails.Create(schoolId, request.FirstName, request.MiddleName, request.LastName, UserType.Student, enquiry.Phone);
                admissionNumber = await StudentAdmissionNumberIssuer.NextAsync(_context, schoolId, enquiry.CampusId, now.UtcDateTime.Year, ct);
                student.AssignAdmissionNumber(admissionNumber);
                _context.UserDetails.Add(student);
                await _context.SaveChangesAsync(ct);

                var profile = StudentProfile.Create(
                    student,
                    new StudentAdmissionDetails(
                        request.DateOfBirth,
                        request.Gender,
                        request.FatherName,
                        request.Nationality,
                        request.Address,
                        request.City,
                        offering.Level.ToString(),
                        request.PreviousSchool,
                        request.GuardianPhone,
                        today),
                    today);
                await _households.PlaceAsync(profile, request.GuardianPhone, ct);

                _context.StudentProfiles.Add(profile);

                var enrolment = Enrolment.Create(schoolId, student.Id, offering.Id);
                if (provisional && request.ProvisionalUntil is { } until)
                {
                    enrolment.MarkProvisional(until);
                }

                _context.Enrolments.Add(enrolment);
                // The child belongs to the campus, as an imported student does, so campus filters include them.
                _context.UserCampuses.Add(UserCampus.Create(schoolId, student.Id, enquiry.CampusId));
                // The first line of the child's status history (EDP-29, SEC-LOG-03).
                _context.StudentStatusChanges.Add(StudentStatusChange.Create(
                    schoolId, student.Id, StudentStatus.Active, StudentStatus.Active, $"Admitted from enquiry {enquiry.Code}", today));
                offering.ReserveSeat();
                enquiry.Enrol(student.Id, now);
                // An enrolled child leaves every waitlist (EDP-29). The other places keep their positions.
                var waitingPlaces = await _context.ClassWaitlistEntries.Where(w => w.EnquiryId == enquiry.Id).ToListAsync(ct);
                _context.ClassWaitlistEntries.RemoveRange(waitingPlaces);
                await _context.SaveChangesAsync(ct);
                await _guardians.LinkAsync(schoolId, enquiry.CampusId, [new AdmittedChild(student.Id, student.LastName, request.FatherName, request.GuardianPhone)], ct);

                return student.PublicId;
            }, cancellationToken);

            await _auditLog.WriteAsync(
                SecurityAuditEventType.UserDetailsCreated,
                SecurityAuditOutcome.Success,
                targetType: nameof(UserDetails),
                targetId: studentPublicId.ToString());

            return studentPublicId;
        }
        catch (DbUpdateException)
        {
            // The transaction rolled back. A concurrent approval shows as a concurrency token or as the unique index on the
            // admission number, whichever the database checks first. If the other call admitted the enquiry, answer with its student.
            var current = await _context.AdmissionEnquiries.AsNoTracking()
                .Where(e => e.Id == enquiryId)
                .Select(e => new { e.Status, e.EnrolledUserDetailsId })
                .SingleAsync(cancellationToken);

            if (current.Status == EnquiryStatus.Enrolled && current.EnrolledUserDetailsId is { } winnerId)
            {
                return await StudentPublicIdAsync(winnerId, cancellationToken);
            }

            // Another child took the same admission number at the same moment: the user can try again.
            if (admissionNumber is not null && await _context.UserDetails.AsNoTracking().AnyAsync(u => u.AdmissionNumber == admissionNumber, cancellationToken))
            {
                throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.EnquiryId), ValidationMessages.AdmissionSavedAtTheSameTime)]);
            }

            throw;
        }
    }

    private Task<Guid> StudentPublicIdAsync(int studentId, CancellationToken cancellationToken) =>
        _context.UserDetails.Where(u => u.Id == studentId).Select(u => u.PublicId).SingleAsync(cancellationToken);
}
