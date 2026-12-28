using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Attendance.Queries.GetDailyRegister;

/// <summary>
/// The daily register of a section on a day, with its roll (EDP-33). Students without a saved mark show Present, as the register
/// opens. Only a teacher assigned to the section (or an administrator) sees it, and the user must be allowed on the section's campus.
/// Needs the Attendance module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetDailyRegisterQuery
{
    public Guid SectionId { get; init; }

    public DateOnly Date { get; init; }
}

public class GetDailyRegisterQueryValidator : FluentValidation.AbstractValidator<GetDailyRegisterQuery>
{
    public GetDailyRegisterQueryValidator()
    {
        RuleFor(q => q.SectionId).NotEmpty();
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
        var sectionId = await _context.Sections.ResolveIdAsync(request.SectionId, cancellationToken);
        var section = await _context.Sections.AsNoTracking()
            .Where(s => s.Id == sectionId)
            .Select(s => new { s.Name, s.CampusId, s.PublicId, s.ClassOfferingId })
            .SingleAsync(cancellationToken);
        await RegisterTeachingRules.EnsureCanRegisterAsync(_context, _identityService, _user, sectionId, _campusAccess, _clock, cancellationToken);
        await _campusAccess.EnsureCampusAsync(section.CampusId, ModuleCode.Attendance, AccessRight.View, cancellationToken);

        var register = await _context.AttendanceRegisters.AsNoTracking()
            .Where(r => r.SectionId == sectionId && r.Date == request.Date)
            .Select(r => new { r.Id, r.PublicId, r.IsLocked })
            .FirstOrDefaultAsync(cancellationToken);

        var marks = register is null
            ? new Dictionary<int, (AttendanceStatus Status, string? Remarks)>()
            : await _context.AttendanceMarks.AsNoTracking()
                .Where(m => m.RegisterId == register.Id)
                .ToDictionaryAsync(m => m.StudentUserDetailsId, m => (m.Status, m.Remarks), cancellationToken);

        var students = await AttendanceRoster.ActiveStudents(_context, sectionId).ToListAsync(cancellationToken);
        var onLeave = (await _context.StudentLeaveRequests.AsNoTracking()
                .Where(l => l.CampusId == section.CampusId
                    && l.Status == LeaveStatus.Approved
                    && l.StartDate <= request.Date
                    && l.EndDate >= request.Date)
                .Select(l => l.StudentUserDetailsId)
                .ToListAsync(cancellationToken))
            .ToHashSet();
        // The roll number is the student's number in this class offering (EDP-33), read once for the whole roll.
        var rollNumbers = (await _context.Enrolments.AsNoTracking()
                .Where(e => e.ClassOfferingId == section.ClassOfferingId && e.RollNumber != null)
                .Select(e => new { e.StudentUserDetailsId, e.RollNumber })
                .ToListAsync(cancellationToken))
            .GroupBy(e => e.StudentUserDetailsId)
            .ToDictionary(g => g.Key, g => g.First().RollNumber);
        // A student on approved leave is pre-marked Excused until a teacher saves a different mark (EDP-65).
        var rows = students
            .Select(s =>
            {
                var onApprovedLeave = onLeave.Contains(s.Id);
                var rollNumber = rollNumbers.GetValueOrDefault(s.Id);
                return marks.TryGetValue(s.Id, out var mark)
                    ? new RosterStudentDto(s.PublicId, s.Name, mark.Status, mark.Remarks, onApprovedLeave, rollNumber)
                    : new RosterStudentDto(s.PublicId, s.Name, onApprovedLeave ? AttendanceStatus.Excused : AttendanceStatus.Present, null, onApprovedLeave, rollNumber);
            })
            .ToList();

        var holidayTitle = await _context.Holidays.AsNoTracking()
            .Where(h => h.CampusId == section.CampusId
                && !h.IsTentative
                && h.StartDate <= request.Date
                && h.EndDate >= request.Date
                && (h.AppliesTo == HolidayAudience.Students || h.AppliesTo == HolidayAudience.Both))
            .OrderBy(h => h.Id)
            .Select(h => h.Title)
            .FirstOrDefaultAsync(cancellationToken);

        var periodLock = await _context.PeriodLocks.AsNoTracking()
            .SingleOrDefaultAsync(l => l.CampusId == section.CampusId && l.Section == DataLockSection.AttendanceStudentDaily, cancellationToken);
        var locked = periodLock?.Blocks(request.Date, _clock.GetUtcNow()) ?? false;

        return new DailyRegisterDto(
            section.PublicId,
            section.Name,
            await _context.Campuses.Where(c => c.Id == section.CampusId).Select(c => c.PublicId).SingleAsync(cancellationToken),
            request.Date,
            register?.PublicId,
            register is not null,
            locked,
            register?.IsLocked ?? false,
            rows,
            AttendanceCountsDto.From(rows.Select(r => r.Status)),
            holidayTitle);
    }
}
