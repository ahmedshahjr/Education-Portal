using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Attendance.Queries.GetDailyRegister;

/// <summary>
/// The daily register of a course on a day, with its roll (EDP-33). Students without a saved mark show Present, as the register
/// opens. Only the course's teacher (or an administrator) sees it, and the user must be allowed on the course's campus. Needs the
/// Attendance module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetDailyRegisterQuery
{
    public Guid CourseId { get; init; }

    public DateOnly Date { get; init; }
}

public class GetDailyRegisterQueryValidator : FluentValidation.AbstractValidator<GetDailyRegisterQuery>
{
    public GetDailyRegisterQueryValidator()
    {
        RuleFor(q => q.CourseId).NotEmpty();
    }
}

public class GetDailyRegisterQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public GetDailyRegisterQueryHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user,
        TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _clock = clock;
    }

    public async Task<DailyRegisterDto> Handle(GetDailyRegisterQuery request, CancellationToken cancellationToken)
    {
        var courseId = await _context.Courses.ResolveIdAsync(request.CourseId, cancellationToken);
        var course = await _context.Courses.AsNoTracking()
            .Where(c => c.Id == courseId)
            .Select(c => new { c.Name, c.ClassOfferingId, c.TeacherUserDetailsId, c.CampusId, c.PublicId })
            .SingleAsync(cancellationToken);
        await RegisterTeachingRules.EnsureCanRegisterAsync(_context, _identityService, _user, course.TeacherUserDetailsId, course.ClassOfferingId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(course.CampusId, ModuleCode.Attendance, AccessRight.View, cancellationToken);

        var register = await _context.AttendanceRegisters.AsNoTracking()
            .Where(r => r.CourseId == courseId && r.Date == request.Date)
            .Select(r => new { r.Id, r.PublicId, r.IsLocked })
            .FirstOrDefaultAsync(cancellationToken);

        var marks = register is null
            ? new Dictionary<int, (AttendanceStatus Status, string? Remarks)>()
            : await _context.AttendanceMarks.AsNoTracking()
                .Where(m => m.RegisterId == register.Id)
                .ToDictionaryAsync(m => m.StudentUserDetailsId, m => (m.Status, m.Remarks), cancellationToken);

        var students = await AttendanceRoster.ActiveStudents(_context, course.ClassOfferingId).ToListAsync(cancellationToken);
        var rows = students
            .Select(s => marks.TryGetValue(s.Id, out var mark)
                ? new RosterStudentDto(s.PublicId, s.Name, mark.Status, mark.Remarks)
                : new RosterStudentDto(s.PublicId, s.Name, AttendanceStatus.Present, null))
            .ToList();

        var periodLock = await _context.PeriodLocks.AsNoTracking()
            .SingleOrDefaultAsync(l => l.CampusId == course.CampusId && l.Section == DataLockSection.AttendanceStudentDaily, cancellationToken);
        var locked = periodLock?.Blocks(request.Date, _clock.GetUtcNow()) ?? false;

        return new DailyRegisterDto(
            course.PublicId,
            course.Name,
            await _context.Campuses.Where(c => c.Id == course.CampusId).Select(c => c.PublicId).SingleAsync(cancellationToken),
            request.Date,
            register?.PublicId,
            register is not null,
            locked,
            register?.IsLocked ?? false,
            rows,
            AttendanceCountsDto.From(rows.Select(r => r.Status)));
    }
}
