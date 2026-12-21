using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.ApplyLeave;

/// <summary>
/// Applies for leave for a staff member (EDP-57). The billable days follow the country's weekend days and the campus's
/// holidays, with the weekend sandwich rule. A new application may not overlap another one that is not rejected. Needs the
/// Create right on HR and payroll and the campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Create)]
public record ApplyLeaveCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The staff member's public id.</summary>
    public Guid StaffId { get; init; }

    /// <summary>The campus the leave is recorded on. Campus access is checked on it.</summary>
    public Guid CampusId { get; init; }

    public LeaveType Type { get; init; }

    public DateOnly StartDate { get; init; }

    public DateOnly EndDate { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class ApplyLeaveCommandValidator : AbstractValidator<ApplyLeaveCommand>
{
    public ApplyLeaveCommandValidator()
    {
        RuleFor(c => c.StaffId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.EndDate).GreaterThanOrEqualTo(c => c.StartDate);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(LeaveApplication.ReasonMaxLength);
    }
}

public class ApplyLeaveCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public ApplyLeaveCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(ApplyLeaveCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.Create, cancellationToken);
        var staffId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StaffId, cancellationToken);

        var overlaps = await _context.LeaveApplications.AnyAsync(
            l => l.UserDetailsId == staffId
                && l.Status != LeaveStatus.Rejected
                && l.StartDate <= request.EndDate
                && l.EndDate >= request.StartDate,
            cancellationToken);
        if (overlaps)
        {
            throw new InvalidOperationException("This staff member already has leave that overlaps these days.");
        }

        var weekendDays = await CountryWeekendDaysAsync(schoolId, cancellationToken);
        var holidays = await HolidayDaysAsync(campusId, request.StartDate, request.EndDate, cancellationToken);
        var billableDays = LeaveDayCounter.Count(request.StartDate, request.EndDate, weekendDays, holidays);
        if (billableDays == 0)
        {
            throw new ArgumentException("The leave covers no working day, so there is nothing to apply for.");
        }

        var leave = LeaveApplication.Apply(schoolId, campusId, staffId, request.Type, request.StartDate, request.EndDate, billableDays, request.Reason);
        _context.LeaveApplications.Add(leave);
        await _context.SaveChangesAsync(cancellationToken);
        return leave.PublicId;
    }

    private async Task<IReadOnlyCollection<DayOfWeek>> CountryWeekendDaysAsync(int schoolId, CancellationToken cancellationToken)
    {
        // A school without a country has no weekend in the rules, so every calendar day counts as a working day.
        var countryId = await _context.Schools.Where(s => s.Id == schoolId).Select(s => s.CountryId).FirstOrDefaultAsync(cancellationToken);
        if (countryId is null)
        {
            return [];
        }

        var country = await _context.Countries.AsNoTracking().FirstOrDefaultAsync(c => c.Id == countryId, cancellationToken);
        return country?.WeekendDays ?? [];
    }

    private async Task<HashSet<DateOnly>> HolidayDaysAsync(int campusId, DateOnly start, DateOnly end, CancellationToken cancellationToken)
    {
        // A tentative holiday may still move, so it does not reduce the leave days.
        var ranges = await _context.Holidays
            .AsNoTracking()
            .Where(h => h.CampusId == campusId && !h.IsTentative && h.StartDate <= end && h.EndDate >= start)
            .Select(h => new { h.StartDate, h.EndDate })
            .ToListAsync(cancellationToken);

        var days = new HashSet<DateOnly>();
        foreach (var range in ranges)
        {
            for (var day = range.StartDate; day <= range.EndDate; day = day.AddDays(1))
            {
                days.Add(day);
            }
        }

        return days;
    }
}
