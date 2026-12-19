using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Timetable.Queries.GetMyTeachingDay;

/// <summary>
/// The lessons a teacher teaches on one date (My Teaching Day, EDP-63): the timetable slots of the courses whose teacher is the
/// signed-in person, on that day of the week, in campuses the user can act on. An account with no linked person sees none.
/// Needs the Timetable module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Timetable, Right = AccessRight.View)]
public record GetMyTeachingDayQuery
{
    public DateOnly Date { get; init; }
}

public class GetMyTeachingDayQueryValidator : AbstractValidator<GetMyTeachingDayQuery>
{
    public GetMyTeachingDayQueryValidator()
    {
        RuleFor(q => q.Date).NotEqual(default(DateOnly));
    }
}

public class GetMyTeachingDayQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identity;
    private readonly IUser _user;

    public GetMyTeachingDayQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identity, IUser user)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identity = identity;
        _user = user;
    }

    public async Task<IReadOnlyList<TimetableSlotDto>> Handle(GetMyTeachingDayQuery request, CancellationToken cancellationToken)
    {
        // The account's person. No person (for example the school administrator's own account) means no teaching day.
        if (_user.Id is null || await _identity.FindPersonIdOfAccountAsync(_user.Id) is not { } personId)
        {
            return [];
        }

        var day = ToWeekday(request.Date.DayOfWeek);
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Timetable, AccessRight.View, cancellationToken);
        var allowedIds = allowed?.ToList();

        return await (
            from slot in _context.TimetableSlots.AsNoTracking()
            join course in _context.Courses.AsNoTracking() on slot.CourseId equals course.Id
            where course.TeacherUserDetailsId == personId
                && slot.Day == day
                && (allowedIds == null || allowedIds.Contains(slot.CampusId))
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

    /// <summary>The school week day of a calendar day (Monday is 1 and Sunday is 7, as the enum stores it).</summary>
    public static Weekday ToWeekday(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => Weekday.Monday,
        DayOfWeek.Tuesday => Weekday.Tuesday,
        DayOfWeek.Wednesday => Weekday.Wednesday,
        DayOfWeek.Thursday => Weekday.Thursday,
        DayOfWeek.Friday => Weekday.Friday,
        DayOfWeek.Saturday => Weekday.Saturday,
        _ => Weekday.Sunday,
    };
}
