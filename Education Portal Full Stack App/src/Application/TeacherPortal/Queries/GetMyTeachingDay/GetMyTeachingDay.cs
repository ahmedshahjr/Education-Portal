using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.TeacherPortal.Common;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.TeacherPortal.Queries.GetMyTeachingDay;

/// <summary>
/// The signed-in teacher's lessons for one day ("My Teaching Day", EDP-18). The lessons are the teacher's own courses plus the
/// lessons the teacher covers that day as a substitute (EDP-60, flagged as a cover). A day defaults to today in the school's
/// time zone. Needs the Timetable module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Timetable, Right = AccessRight.View)]
public record GetMyTeachingDayQuery
{
    public DateOnly? Date { get; init; }
}

public class GetMyTeachingDayQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _time;
    private readonly ICurrentTenant _tenant;

    public GetMyTeachingDayQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user, ICampusAccess campusAccess, TimeProvider time, ICurrentTenant tenant)
    {
        _tenant = tenant;
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _time = time;
    }

    public async Task<IReadOnlyList<TeachingDayLessonDto>> Handle(GetMyTeachingDayQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var date = request.Date ?? await SubstituteAccess.TodayAsync(_context, _time, _tenant.SchoolId, cancellationToken);
        var day = ToWeekday(date);
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Timetable, AccessRight.View, cancellationToken))?.ToList();

        var own = await OwnLessonsAsync(personId.Value, day, allowed, cancellationToken);
        var covers = await CoverLessonsAsync(personId.Value, date, day, allowed, cancellationToken);
        return own.Concat(covers).OrderBy(lesson => lesson.Start).ThenBy(lesson => lesson.Id).ToList();
    }

    private Task<List<TeachingDayLessonDto>> OwnLessonsAsync(int teacherId, Weekday day, List<int>? allowed, CancellationToken cancellationToken) =>
        (from slot in _context.TimetableSlots.AsNoTracking()
         join course in _context.Courses.AsNoTracking() on slot.CourseId equals course.Id
         where course.TeacherUserDetailsId == teacherId
             && slot.Day == day
             && (allowed == null || allowed.Contains(slot.CampusId))
         orderby slot.Start, slot.Id
         select new TeachingDayLessonDto(
             slot.PublicId,
             course.PublicId,
             course.Name,
             slot.Day,
             slot.Start,
             slot.End,
             _context.Campuses.Where(c => c.Id == slot.CampusId).Select(c => (Guid?)c.PublicId).FirstOrDefault(),
             slot.Room,
             _context.ClassOfferings.Where(o => o.Id == course.ClassOfferingId).Select(o => (ClassLevel?)o.Level).FirstOrDefault(),
             _context.ClassOfferings.Where(o => o.Id == course.ClassOfferingId).Select(o => o.AcademicYear).FirstOrDefault(),
             false))
        .ToListAsync(cancellationToken);

    private Task<List<TeachingDayLessonDto>> CoverLessonsAsync(int teacherId, DateOnly date, Weekday day, List<int>? allowed, CancellationToken cancellationToken) =>
        (from assignment in _context.SubstituteAssignments.AsNoTracking()
         join slot in _context.TimetableSlots.AsNoTracking() on assignment.TimetableSlotId equals slot.Id
         join course in _context.Courses.AsNoTracking() on slot.CourseId equals course.Id
         where assignment.SubstituteUserDetailsId == teacherId
             && assignment.Date == date
             && assignment.Status == SubstitutionStatus.Covered
             && slot.Day == day
             && (allowed == null || allowed.Contains(slot.CampusId))
         orderby slot.Start, slot.Id
         select new TeachingDayLessonDto(
             slot.PublicId,
             course.PublicId,
             course.Name,
             slot.Day,
             slot.Start,
             slot.End,
             _context.Campuses.Where(c => c.Id == slot.CampusId).Select(c => (Guid?)c.PublicId).FirstOrDefault(),
             slot.Room,
             _context.ClassOfferings.Where(o => o.Id == course.ClassOfferingId).Select(o => (ClassLevel?)o.Level).FirstOrDefault(),
             _context.ClassOfferings.Where(o => o.Id == course.ClassOfferingId).Select(o => o.AcademicYear).FirstOrDefault(),
             true))
        .ToListAsync(cancellationToken);

    /// <summary>Monday is 1 and Sunday is 7, as in <see cref="Weekday"/>.</summary>
    private static Weekday ToWeekday(DateOnly date) => (Weekday)((((int)date.DayOfWeek) + 6) % 7 + 1);
}
