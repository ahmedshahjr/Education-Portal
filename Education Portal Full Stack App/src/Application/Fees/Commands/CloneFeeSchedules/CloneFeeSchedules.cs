using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.CloneFeeSchedules;

/// <summary>
/// Copies the fee schedules of one campus from one academic year to the next (EDP-39, Clone to Next Year). A schedule that
/// already exists in the new year is kept as it is, and an inactive fee head is skipped. Needs the Fees module with the
/// Create right on the campus and an open FeesBilling period for the campus. Returns how many schedules were created.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Create)]
public record CloneFeeSchedulesCommand
{
    public Guid CampusId { get; init; }

    public string FromAcademicYear { get; init; } = string.Empty;

    public string ToAcademicYear { get; init; } = string.Empty;
}

public class CloneFeeSchedulesCommandValidator : AbstractValidator<CloneFeeSchedulesCommand>
{
    public CloneFeeSchedulesCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEqual(Guid.Empty);
        RuleFor(c => c.FromAcademicYear).NotEmpty().MaximumLength(FeeSchedule.AcademicYearMaxLength);
        RuleFor(c => c.ToAcademicYear).NotEmpty().MaximumLength(FeeSchedule.AcademicYearMaxLength);
        RuleFor(c => c.ToAcademicYear).NotEqual(c => c.FromAcademicYear);
    }
}

public class CloneFeeSchedulesCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _clock;

    public CloneFeeSchedulesCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider clock)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _clock = clock;
    }

    public async Task<int> Handle(CloneFeeSchedulesCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Fees, AccessRight.Create, cancellationToken);

        await DataLockRules.EnsureOpenAsync(_context, _clock, campusId, DataLockSection.FeesBilling, DataLockRules.Today(_clock), cancellationToken);

        var fromYear = request.FromAcademicYear.Trim();
        var toYear = request.ToAcademicYear.Trim();

        var source = await _context.FeeSchedules.AsNoTracking()
            .Where(s => s.CampusId == campusId && s.AcademicYear == fromYear)
            .ToListAsync(cancellationToken);

        var activeHeadIds = await _context.FeeHeads.AsNoTracking()
            .Where(f => f.IsActive)
            .Select(f => f.Id)
            .ToListAsync(cancellationToken);

        var existing = await _context.FeeSchedules.AsNoTracking()
            .Where(s => s.CampusId == campusId && s.AcademicYear == toYear)
            .Select(s => new { s.Level, s.FeeHeadId })
            .ToListAsync(cancellationToken);
        var taken = existing.Select(e => (e.Level, e.FeeHeadId)).ToHashSet();

        var created = 0;
        foreach (var item in source)
        {
            if (!activeHeadIds.Contains(item.FeeHeadId) || taken.Contains((item.Level, item.FeeHeadId)))
            {
                continue;
            }

            var schedule = FeeSchedule.Create(schoolId, campusId, toYear, item.Level, item.FeeHeadId);
            schedule.Change(toYear, item.Amount, item.DueDay, item.LateFeePerDay, item.LateFeeCap, item.SiblingDiscountPercent);
            _context.FeeSchedules.Add(schedule);
            created++;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return created;
    }
}
