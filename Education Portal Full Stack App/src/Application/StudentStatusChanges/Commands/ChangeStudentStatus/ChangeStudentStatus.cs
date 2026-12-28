using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Application.StudentStatusChanges.Common;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentStatusChanges.Commands.ChangeStudentStatus;

/// <summary>
/// Suspends, reinstates, withdraws or transfers out a student (EDP-30). Suspension and reinstatement need the Students Edit
/// right; withdrawal and transfer out also need the Approve right, refuse while the student holds a library book or a school asset,
/// and issue the next Transfer Certificate (TC-YYYY-NNNN).
/// The right is checked on every campus where the student is enrolled. The change is kept in the status history.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Edit)]
public record ChangeStudentStatusCommand
{
    /// <summary>The student's person public id.</summary>
    public Guid StudentId { get; init; }

    /// <summary>Active reinstates a suspended student. Suspended, Withdrawn and TransferredOut are the other targets.</summary>
    public StudentStatus Status { get; init; }

    /// <summary>Why the status changes. Required, up to 500 characters.</summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>The day the change takes effect. Not before the admission date.</summary>
    public DateOnly EffectiveDate { get; init; }
}

/// <summary>The result of a status change: the new status and, when the student left, the Transfer Certificate number.</summary>
public sealed record StudentStatusChangeDto(StudentStatus Status, string? TransferCertificateNumber);

public class ChangeStudentStatusCommandValidator : AbstractValidator<ChangeStudentStatusCommand>
{
    public ChangeStudentStatusCommandValidator()
    {
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.Status).IsInEnum();
        RuleFor(c => c.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason) && reason.Trim().Length <= StudentStatusChange.ReasonMaxLength)
            .WithMessage(_ => ValidationMessages.StudentStatusReasonRequired);
    }
}

public class ChangeStudentStatusCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public ChangeStudentStatusCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<StudentStatusChangeDto> Handle(ChangeStudentStatusCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

        // Looked up through the tenant-filtered query, so another school's student is a 404.
        var profile = await _context.StudentProfiles
            .Where(s => s.SchoolId == schoolId && s.UserDetails.PublicId == request.StudentId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(request.StudentId.ToString(), nameof(StudentProfile));

        // The campuses where the student is enrolled. The user needs the right on every one of them.
        var campusIds = await (
            from enrolment in _context.Enrolments
            join offering in _context.ClassOfferings on enrolment.ClassOfferingId equals offering.Id
            where enrolment.SchoolId == schoolId && enrolment.StudentUserDetailsId == profile.UserDetailsId
            select offering.CampusId).Distinct().ToListAsync(cancellationToken);
        if (campusIds.Count == 0)
        {
            throw new NotFoundException(request.StudentId.ToString(), nameof(StudentProfile));
        }

        var leaving = request.Status is StudentStatus.Withdrawn or StudentStatus.TransferredOut;
        foreach (var campusId in campusIds)
        {
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Students, AccessRight.Edit, cancellationToken);
            if (leaving)
            {
                await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Students, AccessRight.Approve, cancellationToken);
            }
        }

        if (!profile.CanMoveTo(request.Status))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Status), ValidationMessages.StudentStatusNotAllowed)]);
        }

        if (request.EffectiveDate < profile.AdmissionDate)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.EffectiveDate), ValidationMessages.StudentStatusDateBeforeAdmission)]);
        }

        // A student who still holds a library book or a school asset, or still owes fees, cannot leave (EDP-20, EDP-30).
        if (leaving)
        {
            var blockers = await StudentLeavingBlockers.ReadAsync(_context, profile.UserDetailsId, cancellationToken);
            if (!blockers.CanLeave)
            {
                var failures = new List<ValidationFailure>();
                if (blockers.OpenLibraryLoans > 0 || blockers.HeldAssets > 0)
                {
                    failures.Add(new ValidationFailure(nameof(request.Status), ValidationMessages.StudentStatusItemsOutstanding));
                }

                if (blockers.FeesOutstanding > 0m)
                {
                    failures.Add(new ValidationFailure(nameof(request.Status), ValidationMessages.StudentStatusFeesOutstanding));
                }

                throw new EducationPortal.Application.Common.Exceptions.ValidationException(failures);
            }

            // Withdrawals are closed on each campus of the student during a closed period (period data locks).
            foreach (var campusId in campusIds)
            {
                await DataLockRules.EnsureOpenAsync(_context, _timeProvider, campusId, DataLockSection.StudentsWithdrawals, request.EffectiveDate, cancellationToken);
            }
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        return await _context.ExecuteInTransactionAsync(async ct =>
        {
            var change = profile.MoveTo(request.Status, request.Reason, request.EffectiveDate);
            _context.StudentStatusChanges.Add(change);

            string? certificate = null;
            if (leaving)
            {
                // The next number of the year. The unique index on the number stops two certificates from sharing one.
                var prefix = $"TC-{today.Year:0000}-";
                var issued = await _context.TransferCertificates.CountAsync(t => t.SchoolId == schoolId && t.Number.StartsWith(prefix), ct);
                certificate = TransferCertificate.NumberFor(today.Year, issued + 1);
                _context.TransferCertificates.Add(TransferCertificate.Create(schoolId, profile.UserDetailsId, certificate, today));

                // A boarder who leaves gives up the bed on the day the change takes effect (EDP-72).
                await HostelBeds.ReleaseStudentBedAsync(_context, profile.UserDetailsId, request.EffectiveDate, ct);

                // The transport seat is freed too, so it can be given to another student and is not billed again (EDP-71).
                await TransportSeats.ReleaseStudentSeatAsync(_context, profile.UserDetailsId, request.EffectiveDate, ct);
            }

            await _context.SaveChangesAsync(ct);
            return new StudentStatusChangeDto(profile.Status, certificate);
        }, cancellationToken);
    }
}
