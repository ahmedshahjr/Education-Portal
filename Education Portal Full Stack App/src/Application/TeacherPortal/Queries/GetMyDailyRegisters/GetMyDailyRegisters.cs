using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.TeacherPortal.Queries.GetMyDailyRegisters;

/// <summary>The attendance state of one of the teacher's courses on a day (My Teaching Day, homeroom attendance, EDP-63).</summary>
public sealed record MyDailyRegisterDto(Guid CourseId, string CourseName, DateOnly Date, bool Saved, bool Locked);

/// <summary>
/// The attendance register of each course the signed-in teacher teaches, for one day: whether it is saved and whether it is locked.
/// An account with no linked person sees none, and only campuses the user can act on are shown. Needs the Attendance module and
/// the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetMyDailyRegistersQuery
{
    /// <summary>The day asked for; the server uses today (UTC) when it is not given.</summary>
    public DateOnly? Date { get; init; }
}

public class GetMyDailyRegistersQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identity;
    private readonly IUser _user;
    private readonly TimeProvider _time;

    public GetMyDailyRegistersQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identity, IUser user, TimeProvider time)
    {
        _context = context;
        _campusAccess = campusAccess;
        _identity = identity;
        _user = user;
        _time = time;
    }

    public async Task<IReadOnlyList<MyDailyRegisterDto>> Handle(GetMyDailyRegistersQuery request, CancellationToken cancellationToken)
    {
        if (_user.Id is null || await _identity.FindPersonIdOfAccountAsync(_user.Id) is not { } personId)
        {
            return [];
        }

        var date = request.Date ?? DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken))?.ToList();

        return await (
            from course in _context.Courses.AsNoTracking()
            join register in _context.AttendanceRegisters.AsNoTracking()
                on new { course.Id, Date = date } equals new { Id = register.CourseId, register.Date } into registers
            from register in registers.DefaultIfEmpty()
            where course.TeacherUserDetailsId == personId
                && (allowed == null || allowed.Contains(course.CampusId))
            orderby course.Name
            select new MyDailyRegisterDto(
                course.PublicId,
                course.Name,
                date,
                register != null,
                register != null && register.IsLocked))
            .ToListAsync(cancellationToken);
    }
}
