using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Time;
using EducationPortal.Application.StudentPortal.Common;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyStudentDay;

/// <summary>
/// The signed-in student's lessons for one day (EDP-64). The student is the person the account belongs to, and only the lessons of
/// the classes the student is enrolled in are returned. A day defaults to today in the school's time zone. Read only. Needs the Timetable module
/// and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Timetable, Right = AccessRight.View)]
public record GetMyStudentDayQuery
{
    public DateOnly? Date { get; init; }
}

public class GetMyStudentDayQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _time;
    private readonly ICurrentTenant _tenant;

    public GetMyStudentDayQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user, ICampusAccess campusAccess, TimeProvider time, ICurrentTenant tenant)
    {
        _tenant = tenant;
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _time = time;
    }

    public async Task<IReadOnlyList<StudentLessonDto>> Handle(GetMyStudentDayQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        // Today is the school's day, not UTC's (EDP-64).
        var date = request.Date ?? await SchoolDate.TodayAsync(_context, _time, _tenant.SchoolId, cancellationToken);
        var day = TimetableDays.ForDate(date);
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Timetable, AccessRight.View, cancellationToken))?.ToList();

        var enrolledOfferings = _context.Enrolments.AsNoTracking()
            .Where(e => e.StudentUserDetailsId == personId.Value)
            .Select(e => e.ClassOfferingId);

        return await (
            from slot in _context.TimetableSlots.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on slot.CourseId equals course.Id
            join teacher in _context.UserDetails.AsNoTracking() on course.TeacherUserDetailsId equals teacher.Id
            where enrolledOfferings.Contains(course.ClassOfferingId)
                && slot.Day == day
                && (allowed == null || allowed.Contains(slot.CampusId))
            orderby slot.Start, slot.Id
            select new StudentLessonDto(
                slot.PublicId,
                course.PublicId,
                course.Name,
                teacher.FirstName + " " + teacher.LastName,
                slot.Day,
                slot.Start,
                slot.End,
                _context.Campuses.Where(c => c.Id == slot.CampusId).Select(c => (Guid?)c.PublicId).FirstOrDefault(),
                slot.Room))
            .ToListAsync(cancellationToken);
    }
}
