using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.TeacherPortal.Queries.GetMyDailyRegisters;

/// <summary>The attendance state of one of the teacher's sections on a day (My Teaching Day, homeroom attendance, EDP-63).</summary>
public sealed record MyDailyRegisterDto(Guid SectionId, string SectionName, DateOnly Date, bool Saved, bool Locked);

/// <summary>
/// The attendance register of each section the signed-in teacher is assigned to, for one day: whether it is saved and whether it is locked.
/// An account with no linked person sees none, and only campuses the user can act on are shown. Needs the Attendance module and
/// the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetMyDailyRegistersQuery
{
    /// <summary>The day asked for; the server uses today in the school's time zone when it is not given.</summary>
    public DateOnly? Date { get; init; }
}

public class GetMyDailyRegistersQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identity;
    private readonly IUser _user;
    private readonly TimeProvider _time;
    private readonly ICurrentTenant _tenant;

    public GetMyDailyRegistersQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identity, IUser user, TimeProvider time, ICurrentTenant tenant)
    {
        _tenant = tenant;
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

        var date = request.Date ?? await SubstituteAccess.TodayAsync(_context, _time, _tenant.SchoolId, cancellationToken);
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken))?.ToList();

        return await (
            from assignment in _context.TeacherSectionAssignments.AsNoTracking()
            join section in _context.Sections.AsNoTracking() on assignment.SectionId equals section.Id
            join register in _context.AttendanceRegisters.AsNoTracking()
                on new { SectionId = (int?)section.Id, Date = date } equals new { register.SectionId, register.Date } into registers
            from register in registers.DefaultIfEmpty()
            where assignment.TeacherUserDetailsId == personId
                && (allowed == null || allowed.Contains(section.CampusId))
            orderby section.Name
            select new MyDailyRegisterDto(
                section.PublicId,
                section.Name,
                date,
                register != null,
                register != null && register.IsLocked))
            .ToListAsync(cancellationToken);
    }
}
