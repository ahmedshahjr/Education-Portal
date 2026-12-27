using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Application.Timetable.Substitutes;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Timetable.Queries.GetSubstitutionPeriods;

/// <summary>
/// The lessons whose teacher is on approved leave in a date range (EDP-60), each marked uncovered or covered. A lesson is
/// uncovered until a substitute is assigned for that date; holidays of the campus are not taught and are left out. The range
/// is at most 62 days. A user sees the campuses they may view (<see cref="ICampusAccess"/>). Needs the Timetable module and the
/// View right.
/// </summary>
[Authorize(Module = ModuleCode.Timetable, Right = AccessRight.View)]
public record GetSubstitutionPeriodsQuery
{
    public const int MaxRangeDays = 62;

    public DateOnly From { get; init; }

    public DateOnly To { get; init; }

    /// <summary>Only one campus. Campus access still applies.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>When true, lessons that already have a substitute are left out.</summary>
    public bool UncoveredOnly { get; init; }
}

public class GetSubstitutionPeriodsQueryValidator : AbstractValidator<GetSubstitutionPeriodsQuery>
{
    public GetSubstitutionPeriodsQueryValidator()
    {
        RuleFor(q => q.From).NotEmpty();
        RuleFor(q => q.To).GreaterThanOrEqualTo(q => q.From);
        RuleFor(q => q).Must(q => q.To.DayNumber - q.From.DayNumber < GetSubstitutionPeriodsQuery.MaxRangeDays)
            .WithMessage(_ => string.Format(CultureInfo.CurrentCulture, ValidationMessages.SubstituteRangeTooLong, GetSubstitutionPeriodsQuery.MaxRangeDays));
    }
}

public class GetSubstitutionPeriodsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetSubstitutionPeriodsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<SubstitutionPeriodDto>> Handle(GetSubstitutionPeriodsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        int? campusFilter = request.CampusId is { } campusPublicId
            ? await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(campusPublicId, cancellationToken)
            : null;
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Timetable, AccessRight.View, cancellationToken))?.ToList();

        var leaves = await _context.LeaveApplications.AsNoTracking()
            .Where(l => l.SchoolId == schoolId && l.Status == LeaveStatus.Approved && l.StartDate <= request.To && l.EndDate >= request.From)
            .Select(l => new { l.UserDetailsId, l.StartDate, l.EndDate })
            .ToListAsync(cancellationToken);
        if (leaves.Count == 0)
        {
            return [];
        }

        var teacherIds = leaves.Select(l => l.UserDetailsId).Distinct().ToList();
        var slots = await (
            from slot in _context.TimetableSlots.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on slot.CourseId equals course.Id
            join offering in _context.ClassOfferings.AsNoTracking() on course.ClassOfferingId equals offering.Id
            where teacherIds.Contains(course.TeacherUserDetailsId)
                && (allowed == null || allowed.Contains(slot.CampusId))
                && (campusFilter == null || slot.CampusId == campusFilter)
            select new SlotLine(slot.Id, slot.PublicId, slot.CampusId, slot.Day, slot.Start, slot.End, course.Name, offering.Level, course.TeacherUserDetailsId))
            .ToListAsync(cancellationToken);
        var slotsByTeacher = slots.ToLookup(s => s.TeacherId);

        var campusIds = slots.Select(s => s.CampusId).Distinct().ToList();
        var holidays = await _context.Holidays.AsNoTracking()
            .Where(h => campusIds.Contains(h.CampusId) && !h.IsTentative && h.StartDate <= request.To && h.EndDate >= request.From)
            .Select(h => new { h.CampusId, h.StartDate, h.EndDate })
            .ToListAsync(cancellationToken);
        var holidayDays = new HashSet<(int CampusId, DateOnly Day)>();
        foreach (var holiday in holidays)
        {
            for (var day = holiday.StartDate; day <= holiday.EndDate; day = day.AddDays(1))
            {
                holidayDays.Add((holiday.CampusId, day));
            }
        }

        // Each lesson of an absent teacher on each day of their leave, within the range, that the school teaches.
        var lessonDays = new List<(SlotLine Slot, DateOnly Date)>();
        var seen = new HashSet<(int SlotId, DateOnly Date)>();
        foreach (var leave in leaves)
        {
            var first = leave.StartDate > request.From ? leave.StartDate : request.From;
            var last = leave.EndDate < request.To ? leave.EndDate : request.To;
            foreach (var slot in slotsByTeacher[leave.UserDetailsId])
            {
                for (var day = first; day <= last; day = day.AddDays(1))
                {
                    if (SubstituteRules.ToWeekday(day) != slot.Day || holidayDays.Contains((slot.CampusId, day)) || !seen.Add((slot.Id, day)))
                    {
                        continue;
                    }

                    lessonDays.Add((slot, day));
                }
            }
        }

        var assignments = await (
            from assignment in _context.SubstituteAssignments.AsNoTracking()
            join substitute in _context.UserDetails.AsNoTracking() on assignment.SubstituteUserDetailsId equals substitute.Id
            where assignment.SchoolId == schoolId
                && assignment.Status == SubstitutionStatus.Covered
                && assignment.Date >= request.From && assignment.Date <= request.To
            select new { assignment.TimetableSlotId, assignment.Date, AssignmentId = assignment.PublicId, SubstituteId = substitute.PublicId, substitute.FirstName, substitute.LastName })
            .ToListAsync(cancellationToken);
        var coverByLesson = assignments.ToDictionary(a => (a.TimetableSlotId, a.Date));

        var cancellations = await (
            from assignment in _context.SubstituteAssignments.AsNoTracking()
            join substitute in _context.UserDetails.AsNoTracking() on assignment.SubstituteUserDetailsId equals substitute.Id
            where assignment.SchoolId == schoolId
                && assignment.Status == SubstitutionStatus.Cancelled
                && assignment.Date >= request.From && assignment.Date <= request.To
            select new { assignment.TimetableSlotId, assignment.Date, AssignmentId = assignment.PublicId, SubstituteId = substitute.PublicId, substitute.FirstName, substitute.LastName })
            .ToListAsync(cancellationToken);
        var cancelledByLesson = cancellations.ToLookup(a => (a.TimetableSlotId, a.Date));
        var teachers = await _context.UserDetails.AsNoTracking()
            .Where(u => teacherIds.Contains(u.Id))
            .Select(u => new { u.Id, u.PublicId, u.FirstName, u.LastName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);
        var campuses = await _context.Campuses.AsNoTracking()
            .Where(c => c.SchoolId == schoolId)
            .Select(c => new { c.Id, c.PublicId, c.Name })
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        var rows = new List<SubstitutionPeriodDto>();
        foreach (var (slot, date) in lessonDays)
        {
            var teacherRow = teachers[slot.TeacherId];
            var teacher = (teacherRow.PublicId, teacherRow.FirstName, teacherRow.LastName);
            var campusRow = campuses[slot.CampusId];
            var campus = (campusRow.PublicId, campusRow.Name);

            // The cancelled covers of the lesson stay as history rows above the lesson's current row.
            if (!request.UncoveredOnly)
            {
                foreach (var cancelled in cancelledByLesson[(slot.Id, date)])
                {
                    rows.Add(ToRow(slot, date, teacher, campus, SubstitutionStatus.Cancelled, cancelled.AssignmentId, cancelled.SubstituteId, $"{cancelled.FirstName} {cancelled.LastName}"));
                }
            }

            coverByLesson.TryGetValue((slot.Id, date), out var cover);
            if (request.UncoveredOnly && cover is not null)
            {
                continue;
            }

            rows.Add(cover is null
                ? ToRow(slot, date, teacher, campus, SubstitutionStatus.Uncovered, null, null, null)
                : ToRow(slot, date, teacher, campus, SubstitutionStatus.Covered, cover.AssignmentId, cover.SubstituteId, $"{cover.FirstName} {cover.LastName}"));
        }

        return rows.OrderBy(r => r.Date).ThenBy(r => r.Start).ThenBy(r => r.SlotId).ToList();
    }

    private static SubstitutionPeriodDto ToRow(
        SlotLine slot,
        DateOnly date,
        (Guid PublicId, string FirstName, string LastName) teacher,
        (Guid PublicId, string Name) campus,
        SubstitutionStatus status,
        Guid? assignmentId,
        Guid? substituteId,
        string? substituteName) =>
        new(
            slot.PublicId,
            date,
            slot.Day,
            slot.Start,
            slot.End,
            campus.PublicId,
            campus.Name,
            slot.CourseName,
            slot.Level,
            teacher.PublicId,
            $"{teacher.FirstName} {teacher.LastName}",
            status,
            assignmentId,
            substituteId,
            substituteName);

    private sealed record SlotLine(int Id, Guid PublicId, int CampusId, Weekday Day, TimeOnly Start, TimeOnly End, string CourseName, ClassLevel Level, int TeacherId);
}
