using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Application.Timetable.Substitutes;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Timetable.Queries.GetSubstituteCandidates;

/// <summary>
/// The teachers who can cover one lesson on one date (EDP-60): substitute-eligible teachers of the lesson's campus who are not
/// on leave that day, do not teach or cover another lesson at that time, and are not the absent teacher. Ranked by weekly
/// lessons, fewest first. Needs the Timetable module and the View right on the lesson's campus.
/// </summary>
[Authorize(Module = ModuleCode.Timetable, Right = AccessRight.View)]
public record GetSubstituteCandidatesQuery
{
    /// <summary>The lesson's public id.</summary>
    public Guid SlotId { get; init; }

    /// <summary>The date the substitute would cover.</summary>
    public DateOnly Date { get; init; }
}

public class GetSubstituteCandidatesQueryValidator : AbstractValidator<GetSubstituteCandidatesQuery>
{
    public GetSubstituteCandidatesQueryValidator()
    {
        RuleFor(q => q.SlotId).NotEmpty();
        RuleFor(q => q.Date).NotEmpty();
    }
}

public class GetSubstituteCandidatesQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetSubstituteCandidatesQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<SubstituteCandidateDto>> Handle(GetSubstituteCandidatesQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var slotId = await _context.TimetableSlots.Where(s => s.SchoolId == schoolId).ResolveIdAsync(request.SlotId, cancellationToken);
        var slot = await _context.TimetableSlots.AsNoTracking().FirstAsync(s => s.Id == slotId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(slot.CampusId, ModuleCode.Timetable, AccessRight.View, cancellationToken);

        if (SubstituteRules.ToWeekday(request.Date) != slot.Day)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.Date), ValidationMessages.SubstituteWrongWeekday)]);
        }

        var absentId = await _context.Courses.AsNoTracking()
            .Where(c => c.Id == slot.CourseId)
            .Select(c => c.TeacherUserDetailsId)
            .FirstAsync(cancellationToken);

        var eligible = await _context.StaffProfiles.AsNoTracking()
            .Where(p => p.SchoolId == schoolId && p.CampusId == slot.CampusId && p.SubstituteEligible == true && p.UserDetailsId != absentId)
            .Select(p => p.UserDetailsId)
            .ToListAsync(cancellationToken);
        if (eligible.Count == 0)
        {
            return [];
        }

        var onLeave = await _context.LeaveApplications.AsNoTracking()
            .Where(l => eligible.Contains(l.UserDetailsId) && l.Status == LeaveStatus.Approved && l.StartDate <= request.Date && l.EndDate >= request.Date)
            .Select(l => l.UserDetailsId)
            .ToListAsync(cancellationToken);

        var teachingBusy = await (
            from other in _context.TimetableSlots.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on other.CourseId equals course.Id
            where eligible.Contains(course.TeacherUserDetailsId) && other.Day == slot.Day && other.Start < slot.End && slot.Start < other.End
            select course.TeacherUserDetailsId)
            .ToListAsync(cancellationToken);

        var coveringBusy = await (
            from assignment in _context.SubstituteAssignments.AsNoTracking()
            join other in _context.TimetableSlots.AsNoTracking() on assignment.TimetableSlotId equals other.Id
            where eligible.Contains(assignment.SubstituteUserDetailsId)
                && assignment.Date == request.Date
                && assignment.Status == SubstitutionStatus.Covered
                && other.Start < slot.End && slot.Start < other.End
            select assignment.SubstituteUserDetailsId)
            .ToListAsync(cancellationToken);

        var busy = new HashSet<int>(onLeave.Concat(teachingBusy).Concat(coveringBusy));
        var free = eligible.Where(id => !busy.Contains(id)).ToList();
        if (free.Count == 0)
        {
            return [];
        }

        var weeklyLoad = await (
            from other in _context.TimetableSlots.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on other.CourseId equals course.Id
            where free.Contains(course.TeacherUserDetailsId)
            group other by course.TeacherUserDetailsId into g
            select new { TeacherId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TeacherId, x => x.Count, cancellationToken);

        var people = await _context.UserDetails.AsNoTracking()
            .Where(u => free.Contains(u.Id))
            .Select(u => new { u.Id, u.PublicId, u.FirstName, u.LastName })
            .ToListAsync(cancellationToken);

        return people
            .Select(p => new SubstituteCandidateDto(p.PublicId, $"{p.FirstName} {p.LastName}", weeklyLoad.GetValueOrDefault(p.Id)))
            .OrderBy(c => c.WeeklyPeriods)
            .ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
