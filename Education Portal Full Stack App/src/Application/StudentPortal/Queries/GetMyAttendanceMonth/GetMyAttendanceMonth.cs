using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceMonth;

/// <summary>One day of the signed-in student's attendance in one course, as saved in the daily register.</summary>
public sealed record MyAttendanceDayDto(DateOnly Date, Guid SectionId, string SectionName, AttendanceStatus Status);

/// <summary>
/// The signed-in student's attendance for one calendar month (EDP-64): one row per day and course, and the month's percentage over
/// all those rows. <c>Counts</c> is the month's tally by status.
/// </summary>
public sealed record MyAttendanceMonthDto(int Year, int Month, IReadOnlyList<MyAttendanceDayDto> Days, AttendanceCountsDto Counts);

/// <summary>
/// The signed-in student's own attendance for one month (EDP-64). Only the marks of the student's own person record are read, only
/// on campuses the user may view in the Attendance module. An account with no marks sees an empty month. Read only. Needs the
/// Attendance module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetMyAttendanceMonthQuery
{
    public int Year { get; init; }

    public int Month { get; init; }
}

public class GetMyAttendanceMonthQueryValidator : AbstractValidator<GetMyAttendanceMonthQuery>
{
    public GetMyAttendanceMonthQueryValidator()
    {
        RuleFor(q => q.Year).InclusiveBetween(2000, 2100);
        RuleFor(q => q.Month).InclusiveBetween(1, 12);
    }
}

public class GetMyAttendanceMonthQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyAttendanceMonthQueryHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<MyAttendanceMonthDto> Handle(GetMyAttendanceMonthQuery request, CancellationToken cancellationToken)
    {
        var first = new DateOnly(request.Year, request.Month, 1);
        var last = first.AddMonths(1).AddDays(-1);

        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null)
        {
            return new MyAttendanceMonthDto(request.Year, request.Month, [], AttendanceCountsDto.From([]));
        }

        var allowedCampuses = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken))?.ToList();

        var rows = await (
            from mark in _context.AttendanceMarks.AsNoTracking()
            join register in _context.AttendanceRegisters.AsNoTracking() on mark.RegisterId equals register.Id
            join section in _context.Sections.AsNoTracking() on register.SectionId equals section.Id
            where mark.StudentUserDetailsId == personId.Value
                && register.Date >= first && register.Date <= last
                && (allowedCampuses == null || allowedCampuses.Contains(register.CampusId))
            select new MyAttendanceDayDto(register.Date, section.PublicId, section.Name, mark.Status))
            .ToListAsync(cancellationToken);

        var days = rows
            .OrderBy(r => r.Date)
            .ThenBy(r => r.SectionName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new MyAttendanceMonthDto(request.Year, request.Month, days, AttendanceCountsDto.From(days.Select(d => d.Status)));
    }
}
