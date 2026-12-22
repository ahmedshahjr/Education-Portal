using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.BillFees;

/// <summary>
/// Bulk billing for one campus and one billing period (EDP-41). Each active student of the campus gets one invoice per period
/// with one line per fee schedule of its grade. The sibling discount (rank 2 and later in the household) and the approved concessions
/// valid in the period (EDP-40) are applied. Idempotent: a student who already has an invoice for the
/// period and year is skipped. Needs the Fees module with the Create right on the campus and an open FeesBilling period.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Create)]
public record BillFeesCommand
{
    public Guid CampusId { get; init; }

    public string AcademicYear { get; init; } = string.Empty;

    /// <summary>The billing period as <c>yyyy-MM</c>, for example <c>2026-04</c>.</summary>
    public string BillingPeriod { get; init; } = string.Empty;
}

public record BillFeesResult(int Created, int Skipped);

public class BillFeesCommandValidator : AbstractValidator<BillFeesCommand>
{
    public BillFeesCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEqual(Guid.Empty);
        RuleFor(c => c.AcademicYear).NotEmpty().MaximumLength(FeeInvoice.AcademicYearMaxLength);
        RuleFor(c => c.BillingPeriod).Must(FeeInvoice.BillingPeriodPattern.IsValid);
    }
}

public class BillFeesCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _clock;
    private readonly IIdentityService _identityService;

    public BillFeesCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider clock, IIdentityService identityService)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _clock = clock;
        _identityService = identityService;
    }

    public async Task<BillFeesResult> Handle(BillFeesCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Fees, AccessRight.Create, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _clock, campusId, DataLockSection.FeesBilling, DataLockRules.Today(_clock), cancellationToken);

        var currency = await SchoolCurrency.LoadAsync(_context, schoolId, cancellationToken);
        var year = request.AcademicYear.Trim();
        var period = request.BillingPeriod;
        var periodStart = new DateOnly(int.Parse(period[..4], System.Globalization.CultureInfo.InvariantCulture), int.Parse(period[5..], System.Globalization.CultureInfo.InvariantCulture), 1);

        var schedules = await (
            from s in _context.FeeSchedules.AsNoTracking()
            join h in _context.FeeHeads.AsNoTracking() on s.FeeHeadId equals h.Id
            where s.CampusId == campusId && s.AcademicYear == year && h.IsActive
            select new { s.Id, s.FeeHeadId, s.Level, s.Amount, s.DueDay, s.SiblingDiscountPercent, s.LateFeePerDay, s.LateFeeCap })
            .ToListAsync(cancellationToken);
        if (schedules.Count == 0)
        {
            return new BillFeesResult(0, 0);
        }

        var students = await (
            from uc in _context.UserCampuses.AsNoTracking()
            join p in _context.StudentProfiles.AsNoTracking() on uc.UserDetailsId equals p.UserDetailsId
            where uc.CampusId == campusId && p.Status == StudentStatus.Active
            select new { p.UserDetailsId, p.HouseholdId, p.ClassApplied })
            .ToListAsync(cancellationToken);

        var already = await _context.FeeInvoices.AsNoTracking()
            .Where(i => i.CampusId == campusId && i.AcademicYear == year && i.BillingPeriod == period)
            .Select(i => i.StudentUserDetailsId)
            .ToListAsync(cancellationToken);
        var billed = already.ToHashSet();

        var ranks = await SiblingRanks.ForHouseholdsAsync(_context, students.Where(s => s.HouseholdId is not null).Select(s => s.HouseholdId!.Value), cancellationToken);
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);
        var concessions = await _context.FeeConcessions.AsNoTracking()
            .Where(c => c.CampusId == campusId && c.Status == FeeConcessionStatus.Approved && c.ValidFrom <= periodEnd && c.ValidTo >= periodStart)
            .Select(c => new { c.StudentUserDetailsId, c.DiscountType, c.Value })
            .ToListAsync(cancellationToken);
        var concessionsByStudent = concessions.GroupBy(c => c.StudentUserDetailsId).ToDictionary(g => g.Key, g => g.ToList());

        var created = 0;
        var skipped = 0;
        var issued = new List<FeeInvoice>();
        var dueDay = schedules.Min(s => s.DueDay);
        var dueDate = new DateOnly(periodStart.Year, periodStart.Month, dueDay);
        var decimals = currency.CurrencyDecimals;

        foreach (var student in students)
        {
            if (billed.Contains(student.UserDetailsId))
            {
                skipped++;
                continue;
            }

            var mine = schedules.Where(s => ClassLevelMatch.Matches(student.ClassApplied, s.Level)).ToList();
            if (mine.Count == 0)
            {
                continue;
            }

            var rank = ranks.TryGetValue(student.UserDetailsId, out var r) ? r.Rank : 1;
            // Approved concessions (EDP-40) for the period: percentages add to the sibling discount and cap at 100; amounts are
            // spread over the lines in order. A concession applies to every fee head of the grade (the fee-head filter is open).
            var mineConcessions = concessionsByStudent.TryGetValue(student.UserDetailsId, out var cs) ? cs : [];
            var concessionPct = mineConcessions.Where(c => c.DiscountType == FeeDiscountType.Percent).Sum(c => c.Value);
            var fixedRemaining = mineConcessions.Where(c => c.DiscountType == FeeDiscountType.Amount).Sum(c => c.Value);

            var lines = new List<FeeInvoiceLine>();
            foreach (var s in mine)
            {
                var siblingPct = rank >= 2 ? s.SiblingDiscountPercent : 0m;
                var pct = Math.Min(100m, siblingPct + concessionPct);
                var discount = decimal.Round(s.Amount * pct / 100m, decimals, MidpointRounding.AwayFromZero);
                var fixedHere = Math.Min(fixedRemaining, s.Amount - discount);
                discount += fixedHere;
                fixedRemaining -= fixedHere;
                lines.Add(FeeInvoiceLine.Create(schoolId, 0, s.FeeHeadId, s.Amount, discount, s.LateFeePerDay, s.LateFeeCap));
            }

            var number = $"INV-{Guid.NewGuid():N}"[..FeeInvoice.NumberMaxLength].ToUpperInvariant();
            var invoice = FeeInvoice.Issue(schoolId, campusId, student.UserDetailsId, year, period, dueDate, number, lines);
            _context.FeeInvoices.Add(invoice);
            _context.FeePostings.Add(FeePosting.Queue(invoice));
            issued.Add(invoice);
            created++;
        }

        if (created > 0)
        {
            await QueueFeeInvoiceNoticesAsync(schoolId, issued, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new BillFeesResult(created, skipped);
    }

    /// <summary>Tells each guardian with financial notices on that an invoice was issued for their child (EDP-13).</summary>
    private async Task QueueFeeInvoiceNoticesAsync(int schoolId, IReadOnlyCollection<FeeInvoice> invoices, CancellationToken cancellationToken)
    {
        if (invoices.Count == 0)
        {
            return;
        }

        var links = await GuardianMessages.GuardianLinksAsync(
            _context, schoolId, invoices.Select(i => i.StudentUserDetailsId).Distinct().ToList(), GuardianMessages.Notice.Financial, cancellationToken);
        var language = await GuardianNoticeMessage.SchoolLanguageAsync(_context, schoolId, cancellationToken);
        var now = _clock.GetUtcNow();
        foreach (var invoice in invoices)
        {
            var (subject, body) = GuardianNoticeMessage.FeeInvoice(language, invoice.Number, invoice.DueDate);
            foreach (var link in links.Where(l => l.StudentUserDetailsId == invoice.StudentUserDetailsId))
            {
                await GuardianMessages.QueueForGuardianAsync(
                    _context, _identityService, schoolId, link.GuardianUserDetailsId, subject, body, $"fee-invoice:{invoice.Number}:{link.GuardianUserDetailsId}", now, cancellationToken);
            }
        }
    }
}
