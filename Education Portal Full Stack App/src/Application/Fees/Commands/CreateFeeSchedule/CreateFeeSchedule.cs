using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.CreateFeeSchedule;

/// <summary>
/// Sets the amount of a fee head for one grade in one campus and year (EDP-39). One schedule per campus, year, grade and fee
/// head. Needs the Fees module with the Create right on the campus (SEC-AUTHZ-05) and an open FeesBilling period.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Create)]
public record CreateFeeScheduleCommand
{
    public Guid CampusId { get; init; }

    public string AcademicYear { get; init; } = string.Empty;

    public ClassLevel Level { get; init; }

    public Guid FeeHeadId { get; init; }

    public decimal Amount { get; init; }

    public int DueDay { get; init; }

    public decimal LateFeePerDay { get; init; }

    public decimal LateFeeCap { get; init; }

    public decimal SiblingDiscountPercent { get; init; }
}

public class CreateFeeScheduleCommandValidator : AbstractValidator<CreateFeeScheduleCommand>
{
    public CreateFeeScheduleCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEqual(Guid.Empty);
        RuleFor(c => c.AcademicYear).NotEmpty().MaximumLength(FeeSchedule.AcademicYearMaxLength);
        RuleFor(c => c.Level).IsInEnum();
        RuleFor(c => c.FeeHeadId).NotEqual(Guid.Empty);
        RuleFor(c => c.Amount).GreaterThanOrEqualTo(0);
        RuleFor(c => c.DueDay).InclusiveBetween(FeeSchedule.MinDueDay, FeeSchedule.MaxDueDay);
        RuleFor(c => c.LateFeePerDay).GreaterThanOrEqualTo(0);
        RuleFor(c => c.LateFeeCap).GreaterThanOrEqualTo(0);
        RuleFor(c => c.SiblingDiscountPercent).InclusiveBetween(0, 100);
    }
}

public class CreateFeeScheduleCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _clock;

    public CreateFeeScheduleCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider clock)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _clock = clock;
    }

    public async Task<Guid> Handle(CreateFeeScheduleCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Fees, AccessRight.Create, cancellationToken);

        // Refuses a school without a country: its fees have no currency.
        var currency = await SchoolCurrency.LoadAsync(_context, schoolId, cancellationToken);
        FeeAmountPrecision.Ensure(
            currency,
            (nameof(request.Amount), request.Amount),
            (nameof(request.LateFeePerDay), request.LateFeePerDay),
            (nameof(request.LateFeeCap), request.LateFeeCap));

        var feeHeadId = await _context.FeeHeads.ResolveIdAsync(request.FeeHeadId, cancellationToken);
        var feeHead = await _context.FeeHeads.AsNoTracking().SingleAsync(f => f.Id == feeHeadId, cancellationToken);
        if (!feeHead.IsActive)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.FeeHeadId), ValidationMessages.FeeHeadInactive)]);
        }

        var year = request.AcademicYear.Trim();
        var exists = await _context.FeeSchedules.AnyAsync(
            s => s.CampusId == campusId && s.AcademicYear == year && s.Level == request.Level && s.FeeHeadId == feeHeadId,
            cancellationToken);
        if (exists)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.FeeHeadId), ValidationMessages.FeeScheduleExists)]);
        }

        await DataLockRules.EnsureOpenAsync(_context, _clock, campusId, DataLockSection.FeesBilling, DataLockRules.Today(_clock), cancellationToken);

        var schedule = FeeSchedule.Create(schoolId, campusId, year, request.Level, feeHeadId);
        schedule.Change(year, request.Amount, request.DueDay, request.LateFeePerDay, request.LateFeeCap, request.SiblingDiscountPercent);

        _context.FeeSchedules.Add(schedule);
        await _context.SaveChangesAsync(cancellationToken);
        return schedule.PublicId;
    }
}
