using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Academics.Commands.PromoteStudents;

/// <summary>
/// Year-end promotion of one class (EDP-38): moves each listed student to the next-year class, repeats them in a class of
/// the same level, or graduates them. Students not listed stay where they are. Needs the Academic setup module (View) and the
/// Exams module with the Approve right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.View)]
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.Approve)]
public record PromoteStudentsCommand
{
    /// <summary>The class the students leave, in the closing academic year.</summary>
    public Guid SourceClassOfferingId { get; init; }

    /// <summary>The next-year class that promoted students join. Same campus as the source, another academic year.</summary>
    public Guid PromoteToClassOfferingId { get; init; }

    /// <summary>The next-year class for repeated students, or <c>null</c> when nobody repeats.</summary>
    public Guid? RepeatInClassOfferingId { get; init; }

    /// <summary>The section of the next-year class that promoted students join, or <c>null</c> to leave them without one.</summary>
    public Guid? PromoteToSectionId { get; init; }

    /// <summary>The section of the repeat class that repeated students join, or <c>null</c> to leave them without one.</summary>
    public Guid? RepeatInSectionId { get; init; }

    public IReadOnlyList<PromotionDecisionItem> Decisions { get; init; } = [];

    /// <summary>Closes the source academic year when the promotion is saved, so it becomes read only. Off by default (EDP-38).</summary>
    public bool CloseSourceYear { get; init; }
}

public record PromotionDecisionItem
{
    public Guid StudentId { get; init; }

    public PromotionDecision Decision { get; init; }
}

public record PromotionResultDto
{
    public int Promoted { get; init; }

    public int Repeated { get; init; }

    public int Graduated { get; init; }

    /// <summary>Students that were not active in the source class, or already in the target class. Re-running is safe.</summary>
    public int Skipped { get; init; }
}

public class PromoteStudentsCommandValidator : AbstractValidator<PromoteStudentsCommand>
{
    public PromoteStudentsCommandValidator()
    {
        RuleFor(c => c.SourceClassOfferingId).NotEmpty();
        RuleFor(c => c.PromoteToClassOfferingId).NotEmpty();
        RuleFor(c => c.Decisions).NotNull();
        RuleForEach(c => c.Decisions).ChildRules(d =>
        {
            d.RuleFor(i => i.StudentId).NotEmpty();
            d.RuleFor(i => i.Decision).IsInEnum();
        });
    }
}

public class PromoteStudentsCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _clock;
    private readonly GraduatingStudentMarker _graduates;
    private readonly PromotionSectionPlacement _sections;

    public PromoteStudentsCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider clock, GraduatingStudentMarker graduates, PromotionSectionPlacement sections)
    {
        _graduates = graduates;
        _context = context;
        _campusAccess = campusAccess;
        _clock = clock;
        _sections = sections;
    }

    public async Task<PromotionResultDto> Handle(PromoteStudentsCommand request, CancellationToken cancellationToken)
    {
        var sourceId = await _context.ClassOfferings.ResolveIdAsync(request.SourceClassOfferingId, cancellationToken);
        var promoteToId = await _context.ClassOfferings.ResolveIdAsync(request.PromoteToClassOfferingId, cancellationToken);
        var repeatInId = request.RepeatInClassOfferingId is { } repeat
            ? await _context.ClassOfferings.ResolveIdAsync(repeat, cancellationToken)
            : (int?)null;

        var source = await _context.ClassOfferings.SingleAsync(o => o.Id == sourceId, cancellationToken);
        var promoteTo = await _context.ClassOfferings.SingleAsync(o => o.Id == promoteToId, cancellationToken);
        var repeatIn = repeatInId is { } repeatId
            ? await _context.ClassOfferings.SingleAsync(o => o.Id == repeatId, cancellationToken)
            : null;

        await _campusAccess.EnsureCampusAsync(source.CampusId, ModuleCode.Exams, AccessRight.Approve, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, source.CampusId, DataLockSection.ExamsPromotions, DataLockRules.Today(_clock), cancellationToken);

        EnsureSameCampusAndAnotherYear(source, promoteTo, nameof(request.PromoteToClassOfferingId));
        if (repeatIn is not null)
        {
            EnsureSameCampusAndAnotherYear(source, repeatIn, nameof(request.RepeatInClassOfferingId));
        }

        if (repeatInId is null && request.Decisions.Any(d => d.Decision == PromotionDecision.Repeat))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.RepeatInClassOfferingId), ValidationMessages.PromotionRepeatClassRequired)]);
        }

        var promoteSection = await _sections.FindAsync(request.PromoteToSectionId, promoteToId, nameof(request.PromoteToSectionId), cancellationToken);
        var repeatSection = await _sections.FindAsync(request.RepeatInSectionId, repeatInId, nameof(request.RepeatInSectionId), cancellationToken);

        // A student listed twice is decided once, by the first decision.
        var decisions = request.Decisions.DistinctBy(d => d.StudentId).ToList();
        var studentIds = new Dictionary<Guid, int>();
        foreach (var item in decisions)
        {
            studentIds[item.StudentId] = await _context.UserDetails.ResolveIdAsync(item.StudentId, cancellationToken);
        }

        var sourceEnrolments = await _context.Enrolments
            .Where(e => e.ClassOfferingId == sourceId && studentIds.Values.Contains(e.StudentUserDetailsId))
            .ToListAsync(cancellationToken);

        var result = new PromotionResultDto();
        var toPromote = new List<(Enrolment Enrolment, int TargetId, PromotionDecision Decision)>();

        foreach (var item in decisions)
        {
            var studentId = studentIds[item.StudentId];
            var enrolment = sourceEnrolments.SingleOrDefault(e => e.StudentUserDetailsId == studentId);
            if (enrolment is null || !enrolment.IsActive)
            {
                result = result with { Skipped = result.Skipped + 1 };
                continue;
            }

            if (item.Decision == PromotionDecision.Graduate)
            {
                enrolment.Graduate();
                await _graduates.GraduateAsync(studentId, DataLockRules.Today(_clock), cancellationToken);
                result = result with { Graduated = result.Graduated + 1 };
                continue;
            }

            var targetId = item.Decision == PromotionDecision.Repeat ? repeatInId!.Value : promoteToId;
            toPromote.Add((enrolment, targetId, item.Decision));
        }

        // A student already enrolled in the target class is skipped, so running the promotion twice adds nobody twice.
        var alreadyInTarget = await _context.Enrolments
            .Where(e => (e.ClassOfferingId == promoteToId || e.ClassOfferingId == repeatInId)
                        && studentIds.Values.Contains(e.StudentUserDetailsId))
            .Select(e => new { e.ClassOfferingId, e.StudentUserDetailsId })
            .ToListAsync(cancellationToken);

        var moving = toPromote
            .Where(m => !alreadyInTarget.Any(a => a.ClassOfferingId == m.TargetId && a.StudentUserDetailsId == m.Enrolment.StudentUserDetailsId))
            .ToList();
        result = result with { Skipped = result.Skipped + (toPromote.Count - moving.Count) };

        var seatsNeeded = moving.Count(m => m.TargetId == promoteToId);
        if (seatsNeeded > promoteTo.SeatsAvailable)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.PromoteToClassOfferingId), ValidationMessages.PromotionNotEnoughSeats)]);
        }

        var repeatNeeded = moving.Count(m => m.TargetId != promoteToId);
        if (repeatIn is not null && repeatNeeded > repeatIn.SeatsAvailable)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.RepeatInClassOfferingId), ValidationMessages.PromotionNotEnoughSeats)]);
        }

        foreach (var move in moving)
        {
            var target = move.TargetId == promoteToId ? promoteTo : repeatIn!;
            var next = move.Enrolment.ContinueInto(move.TargetId);
            target.ReserveSeat();
            _context.Enrolments.Add(next);
            _sections.Place(move.TargetId == promoteToId ? promoteSection : repeatSection, next.StudentUserDetailsId);
            result = move.Decision == PromotionDecision.Repeat
                ? result with { Repeated = result.Repeated + 1 }
                : result with { Promoted = result.Promoted + 1 };
        }

        if (request.CloseSourceYear)
        {
            await CloseSourceYearAsync(source, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return result;
    }

    private async Task CloseSourceYearAsync(ClassOffering source, CancellationToken cancellationToken)
    {
        var year = await _context.AcademicYears.SingleOrDefaultAsync(y => y.Name == source.AcademicYear, cancellationToken)
            ?? throw new NotFoundException(source.AcademicYear, nameof(AcademicYear));
        year.SetStatus(AcademicYearStatus.Closed);
    }

    private static void EnsureSameCampusAndAnotherYear(ClassOffering source, ClassOffering target, string field)
    {
        if (target.CampusId != source.CampusId)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(field, ValidationMessages.PromotionTargetSameCampus)]);
        }

        if (string.Equals(target.AcademicYear, source.AcademicYear, StringComparison.Ordinal))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(field, ValidationMessages.PromotionTargetYearMustDiffer)]);
        }
    }
}
