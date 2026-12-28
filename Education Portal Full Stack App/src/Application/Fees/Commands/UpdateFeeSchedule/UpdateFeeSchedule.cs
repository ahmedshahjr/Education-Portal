using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.UpdateFeeSchedule;

/// <summary>
/// Changes the amount, due day, late fines and sibling discount of a schedule (EDP-39). The campus, year, grade and fee head
/// never change. It affects future billing runs only. Needs the Fees module with the Edit right on the campus and an open
/// FeesBilling period.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Edit)]
public record UpdateFeeScheduleCommand
{
    public Guid ScheduleId { get; init; }

    public decimal Amount { get; init; }

    public int DueDay { get; init; }

    public decimal LateFeePerDay { get; init; }

    public decimal LateFeeCap { get; init; }

    public decimal SiblingDiscountPercent { get; init; }
}

public class UpdateFeeScheduleCommandValidator : AbstractValidator<UpdateFeeScheduleCommand>
{
    public UpdateFeeScheduleCommandValidator()
    {
        RuleFor(c => c.ScheduleId).NotEqual(Guid.Empty);
        RuleFor(c => c.Amount).GreaterThanOrEqualTo(0);
        RuleFor(c => c.DueDay).InclusiveBetween(FeeSchedule.MinDueDay, FeeSchedule.MaxDueDay);
        RuleFor(c => c.LateFeePerDay).GreaterThanOrEqualTo(0);
        RuleFor(c => c.LateFeeCap).GreaterThanOrEqualTo(0);
        RuleFor(c => c.SiblingDiscountPercent).InclusiveBetween(0, 100);
    }
}

public class UpdateFeeScheduleCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _clock;

    public UpdateFeeScheduleCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _clock = clock;
    }

    public async Task Handle(UpdateFeeScheduleCommand request, CancellationToken cancellationToken)
    {
        var id = await _context.FeeSchedules.ResolveIdAsync(request.ScheduleId, cancellationToken);
        var schedule = await _context.FeeSchedules.SingleAsync(s => s.Id == id, cancellationToken);

        await _campusAccess.EnsureCampusAsync(schedule.CampusId, ModuleCode.Fees, AccessRight.Edit, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, schedule.CampusId, DataLockSection.FeesBilling, DataLockRules.Today(_clock), cancellationToken);

        var currency = await SchoolCurrency.LoadAsync(_context, schedule.SchoolId, cancellationToken);
        FeeAmountPrecision.Ensure(
            currency,
            (nameof(request.Amount), request.Amount),
            (nameof(request.LateFeePerDay), request.LateFeePerDay),
            (nameof(request.LateFeeCap), request.LateFeeCap));

        schedule.Change(schedule.AcademicYear, request.Amount, request.DueDay, request.LateFeePerDay, request.LateFeeCap, request.SiblingDiscountPercent);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
