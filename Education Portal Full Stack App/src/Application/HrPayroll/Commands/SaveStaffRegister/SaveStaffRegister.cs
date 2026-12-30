using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Time;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.SaveStaffRegister;

/// <summary>
/// Saves the day's register of one campus in one save (EDP-56). It only adds marks: a person already marked that day is
/// left as recorded, because changing a mark is a correction with its own right. Needs the Create right on HR and payroll
/// for the campus. Future dates and closed periods are refused.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Create)]
public record SaveStaffRegisterCommand
{
    public const int MaxEntries = 500;

    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid CampusId { get; init; }

    public DateOnly Date { get; init; }

    public IReadOnlyList<StaffRegisterEntry> Entries { get; init; } = [];
}

/// <summary>One person's status in a saved register.</summary>
public record StaffRegisterEntry(Guid StaffId, StaffAttendanceStatus Status);

public class SaveStaffRegisterCommandValidator : AbstractValidator<SaveStaffRegisterCommand>
{
    public SaveStaffRegisterCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Entries).NotEmpty();
        RuleFor(c => c.Entries.Count).LessThanOrEqualTo(SaveStaffRegisterCommand.MaxEntries);
        RuleForEach(c => c.Entries).ChildRules(entry =>
        {
            entry.RuleFor(e => e.StaffId).NotEmpty();
            entry.RuleFor(e => e.Status).IsInEnum();
        });
    }
}

public class SaveStaffRegisterCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public SaveStaffRegisterCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task Handle(SaveStaffRegisterCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, campusId, DataLockSection.HrStaffAttendanceAndLeaves, request.Date, cancellationToken);
        var today = await SchoolDate.TodayAsync(_context, _clock, schoolId, cancellationToken);
        if (request.Date > today)
        {
            throw CalendarRules.Invalid(nameof(request.Date), ValidationMessages.AttendanceFutureDate);
        }

        var publicIds = request.Entries.Select(e => e.StaffId).Distinct().ToList();
        // Only staff of this campus are accepted, so a register never marks another campus's people.
        var staff = await _context.UserDetails
            .Where(u => u.SchoolId == schoolId && publicIds.Contains(u.PublicId)
                && _context.StaffProfiles.Any(p => p.UserDetailsId == u.Id && p.CampusId == campusId))
            .Select(u => new { u.Id, u.PublicId })
            .ToDictionaryAsync(u => u.PublicId, u => u.Id, cancellationToken);
        if (staff.Count != publicIds.Count)
        {
            throw new NotFoundException(nameof(UserDetails), publicIds.First(id => !staff.ContainsKey(id)).ToString());
        }

        var ids = staff.Values.ToList();
        var marked = await _context.StaffAttendances
            .Where(a => a.Date == request.Date && ids.Contains(a.UserDetailsId))
            .Select(a => a.UserDetailsId)
            .ToListAsync(cancellationToken);

        foreach (var entry in request.Entries.DistinctBy(e => e.StaffId))
        {
            var staffId = staff[entry.StaffId];
            if (!marked.Contains(staffId))
            {
                _context.StaffAttendances.Add(StaffAttendance.Record(schoolId, campusId, staffId, request.Date, entry.Status, today, null));
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
