using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Time;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildTimetable;

/// <summary>
/// One linked child's lessons for one day (EDP-65), only for the classes the child is enrolled in. The parent must be linked to the
/// child with academic notices on; any other child is refused with 403. A day defaults to today (UTC). Read only. Needs the
/// Timetable module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Timetable, Right = AccessRight.View)]
public record GetMyChildTimetableQuery
{
    public Guid StudentId { get; init; }

    public DateOnly? Date { get; init; }
}

public class GetMyChildTimetableQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _time;
    private readonly ICurrentTenant _tenant;

    public GetMyChildTimetableQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user, TimeProvider time, ICurrentTenant tenant)
    {
        _tenant = tenant;
        _context = context;
        _identityService = identityService;
        _user = user;
        _time = time;
    }

    public async Task<IReadOnlyList<TimetableSlotDto>> Handle(GetMyChildTimetableQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireAcademicLinkAsync(_context, parentId, studentId, cancellationToken);

        var date = request.Date ?? await SchoolDate.TodayAsync(_context, _time, _tenant.SchoolId, cancellationToken);
        var day = TimetableDays.ForDate(date);

        var enrolledOfferings = _context.Enrolments.AsNoTracking()
            .Where(e => e.StudentUserDetailsId == studentId)
            .Select(e => e.ClassOfferingId);

        return await (
            from slot in _context.TimetableSlots.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on slot.CourseId equals course.Id
            where enrolledOfferings.Contains(course.ClassOfferingId) && slot.Day == day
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
}
