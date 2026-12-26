using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Timetable.Substitutes;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Timetable.Commands.AssignSubstitute;

/// <summary>
/// Assigns a substitute to one lesson for one date (EDP-60). The absent teacher must be on approved leave that day, the lesson
/// must fall on that weekday, and the substitute must be eligible, on the lesson's campus, free at that time and not already
/// covering another lesson then. The weekly timetable is not changed. Needs the Timetable module and the Create right on the
/// campus of the lesson.
/// </summary>
[Authorize(Module = ModuleCode.Timetable, Right = AccessRight.Create)]
public record AssignSubstituteCommand
{
    /// <summary>The lesson's public id.</summary>
    public Guid SlotId { get; init; }

    /// <summary>The date the substitute covers.</summary>
    public DateOnly Date { get; init; }

    /// <summary>The substitute's person public id.</summary>
    public Guid SubstituteId { get; init; }
}

public class AssignSubstituteCommandValidator : AbstractValidator<AssignSubstituteCommand>
{
    public AssignSubstituteCommandValidator()
    {
        RuleFor(c => c.SlotId).NotEmpty();
        RuleFor(c => c.SubstituteId).NotEmpty();
        RuleFor(c => c.Date).NotEmpty();
    }
}

public class AssignSubstituteCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IIdentityService _identityService;
    private readonly TimeProvider _clock;

    public AssignSubstituteCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IIdentityService identityService, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _identityService = identityService;
        _clock = clock;
    }

    public async Task<Guid> Handle(AssignSubstituteCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var slotId = await _context.TimetableSlots.Where(s => s.SchoolId == schoolId).ResolveIdAsync(request.SlotId, cancellationToken);
        var slot = await _context.TimetableSlots.AsNoTracking().FirstAsync(s => s.Id == slotId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(slot.CampusId, ModuleCode.Timetable, AccessRight.Create, cancellationToken);

        if (SubstituteRules.ToWeekday(request.Date) != slot.Day)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.SubstituteId), ValidationMessages.SubstituteWrongWeekday)]);
        }

        var absentId = await _context.Courses.AsNoTracking()
            .Where(c => c.Id == slot.CourseId)
            .Select(c => c.TeacherUserDetailsId)
            .FirstAsync(cancellationToken);
        if (!await SubstituteRules.IsOnApprovedLeaveAsync(_context, absentId, request.Date, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.SubstituteId), ValidationMessages.SubstituteNoApprovedLeave)]);
        }

        if (await _context.SubstituteAssignments.AnyAsync(a => a.TimetableSlotId == slotId && a.Date == request.Date && a.Status == SubstitutionStatus.Covered, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.SubstituteId), ValidationMessages.SubstituteAlreadyCovered)]);
        }

        var substituteId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.SubstituteId, cancellationToken);
        if (substituteId == absentId)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.SubstituteId), ValidationMessages.SubstituteSelf)]);
        }

        var eligible = await _context.StaffProfiles.AnyAsync(
            p => p.UserDetailsId == substituteId && p.CampusId == slot.CampusId && p.SubstituteEligible == true,
            cancellationToken);
        if (!eligible)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.SubstituteId), ValidationMessages.SubstituteNotEligible)]);
        }

        if (await SubstituteRules.IsOnApprovedLeaveAsync(_context, substituteId, request.Date, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.SubstituteId), ValidationMessages.SubstituteOnLeave)]);
        }

        if (await SubstituteRules.HasTeachingClashAsync(_context, substituteId, slot.Day, slot.Start, slot.End, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.SubstituteId), ValidationMessages.SubstituteTeachingClash)]);
        }

        if (await SubstituteRules.HasSubstitutionClashAsync(_context, substituteId, request.Date, slot.Start, slot.End, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.SubstituteId), ValidationMessages.SubstituteCoveringClash)]);
        }

        var assignment = SubstituteAssignment.Assign(schoolId, slot.CampusId, slotId, request.Date, absentId, substituteId);
        _context.SubstituteAssignments.Add(assignment);
        var courseName = await _context.Courses.AsNoTracking().Where(c => c.Id == slot.CourseId).Select(c => c.Name).SingleAsync(cancellationToken);
        await SubstituteAlerts.QueueAssignedAsync(_context, _identityService, schoolId, assignment, courseName, slot.Start, slot.End, _clock.GetUtcNow(), cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return assignment.PublicId;
    }
}
