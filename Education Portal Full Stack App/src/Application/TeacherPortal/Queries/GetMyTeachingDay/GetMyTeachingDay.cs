using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.TeacherPortal.Queries.GetMyTeachingDay;

/// <summary>
/// The signed-in teacher's lessons for one day ("My Teaching Day", EDP-18). The teacher is the person the account belongs to, and
/// only the lessons of the teacher's own courses are returned. A day defaults to today (UTC for now; the school's own time zone
/// is not yet applied). Needs the Timetable module and the View right.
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

    public GetMyTeachingDayQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user, ICampusAccess campusAccess, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _time = time;
    }

    public async Task<IReadOnlyList<TimetableSlotDto>> Handle(GetMyTeachingDayQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var date = request.Date ?? DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        var day = ToWeekday(date);
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Timetable, AccessRight.View, cancellationToken))?.ToList();

        return await (
            from slot in _context.TimetableSlots.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on slot.CourseId equals course.Id
            where course.TeacherUserDetailsId == personId.Value
                && slot.Day == day
                && (allowed == null || allowed.Contains(slot.CampusId))
            orderby slot.Start, slot.Id
            select new TimetableSlotDto(
                slot.PublicId,
                course.PublicId,
                course.Name,
                slot.Day,
                slot.Start,
                slot.End,
                _context.Campuses.Where(c => c.Id == slot.CampusId).Select(c => (Guid?)c.PublicId).FirstOrDefault(),
                slot.Room))
            .ToListAsync(cancellationToken);
    }

    /// <summary>Monday is 1 and Sunday is 7, as in <see cref="Weekday"/>.</summary>
    private static Weekday ToWeekday(DateOnly date) => (Weekday)((((int)date.DayOfWeek) + 6) % 7 + 1);
}
