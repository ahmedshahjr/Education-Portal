using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyTimetable;

/// <summary>
/// The timetable lessons of the signed-in student's own courses (EDP-64). Only the courses of the student's own enrolments are
/// read, and only lessons on campuses the user may view in the Timetable module. An account that is not a student's sees nothing.
/// Needs the Timetable module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Timetable, Right = AccessRight.View)]
public record GetMyTimetableQuery;

public class GetMyTimetableQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyTimetableQueryHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<TimetableSlotDto>> Handle(GetMyTimetableQuery request, CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return [];
        }

        var isStudent = await _context.StudentProfiles.AsNoTracking().AnyAsync(p => p.UserDetailsId == personId.Value, cancellationToken);
        if (!isStudent)
        {
            return [];
        }

        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Timetable, AccessRight.View, cancellationToken);
        var allowedIds = allowed?.ToList();

        return await (
            from enrolment in _context.Enrolments.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on enrolment.ClassOfferingId equals course.ClassOfferingId
            join slot in _context.TimetableSlots.AsNoTracking() on course.Id equals slot.CourseId
            where enrolment.StudentUserDetailsId == personId.Value
                && (allowedIds == null || allowedIds.Contains(slot.CampusId))
            orderby slot.Day, slot.Start, slot.Id
            select new TimetableSlotDto(
                slot.PublicId,
                course.PublicId,
                course.Name,
                slot.Day,
                slot.Start,
                slot.End,
                _context.Campuses.Where(c => c.Id == slot.CampusId).Select(c => (Guid?)c.PublicId).FirstOrDefault(),
                slot.Room))
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
