using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.BillFees;

/// <summary>
/// Bulk billing for one campus and one billing period (EDP-41). Each active student of the campus gets one invoice per period
/// with one line per fee schedule of its grade, the transport seat (EDP-71), the hostel boarding charge of its room and the hostel meal charge of its building. The sibling discount (rank 2 and later in the household) and the approved concessions
/// valid in the period (EDP-40) are applied. A concession applies only to the fee heads it names, or to every head when it names none. Idempotent: a student who already has an invoice for the
/// period and year is skipped. Needs the Fees module with the Create right on the campus and an open FeesBilling period.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Create)]
public record BillFeesCommand
{
    public Guid CampusId { get; init; }

    public string AcademicYear { get; init; } = string.Empty;

    /// <summary>The billing period as <c>yyyy-MM</c>, for example <c>2026-04</c>.</summary>
    public string BillingPeriod { get; init; } = string.Empty;

    /// <summary>Bills only the students of this grade. Left out bills every grade.</summary>
    public ClassLevel? Level { get; init; }

    /// <summary>Bills only the students enrolled in this section for the year, such as "A". Blank bills every section.</summary>
    public string? Section { get; init; }
}

public record BillFeesResult(int Created, int Skipped);

public class BillFeesCommandValidator : AbstractValidator<BillFeesCommand>
{
    public BillFeesCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEqual(Guid.Empty);
        RuleFor(c => c.AcademicYear).NotEmpty().MaximumLength(FeeInvoice.AcademicYearMaxLength);
        RuleFor(c => c.BillingPeriod).Must(FeeInvoice.BillingPeriodPattern.IsValid);
        RuleFor(c => c.Level).IsInEnum();
        RuleFor(c => c.Section).MaximumLength(Section.NameMaxLength);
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
        var seatCharges = await TransportSeatCharges.ForPeriodAsync(_context, campusId, periodStart, periodStart.AddMonths(1).AddDays(-1), cancellationToken);
        var boardingCharges = await HostelBoardingCharges.ForPeriodAsync(_context, campusId, periodStart, periodStart.AddMonths(1).AddDays(-1), cancellationToken);
        var mealCharges = await HostelMealCharges.ForPeriodAsync(_context, campusId, periodStart, periodStart.AddMonths(1).AddDays(-1), cancellationToken);
        if (schedules.Count == 0 && seatCharges.Count == 0 && boardingCharges.Count == 0 && mealCharges.Count == 0)
        {
            return new BillFeesResult(0, 0);
        }

        // A boarder or rider of this campus is billed even without a campus assignment: the charge itself places them here.
        var charged = seatCharges.Keys.Concat(boardingCharges.Keys).Concat(mealCharges.Keys).Distinct().ToList();
        var students = await (
            from p in _context.StudentProfiles.AsNoTracking()
            where p.SchoolId == schoolId && p.Status == StudentStatus.Active
                && (charged.Contains(p.UserDetailsId) || _context.UserCampuses.Any(uc => uc.UserDetailsId == p.UserDetailsId && uc.CampusId == campusId))
            select new { p.UserDetailsId, p.HouseholdId, p.ClassApplied })
            .ToListAsync(cancellationToken);
        var inClass = await BillingClass.StudentsAsync(_context, campusId, year, request.Level, request.Section, cancellationToken);
        if (inClass is not null)
        {
            students = students.Where(s => inClass.Contains(s.UserDetailsId)).ToList();
        }

        var already = await _context.FeeInvoices.AsNoTracking()
            .Where(i => i.CampusId == campusId && i.AcademicYear == year && i.BillingPeriod == period)
            .Select(i => i.StudentUserDetailsId)
            .ToListAsync(cancellationToken);
        var billed = already.ToHashSet();

        var ranks = await SiblingRanks.ForHouseholdsAsync(_context, students.Where(s => s.HouseholdId is not null).Select(s => s.HouseholdId!.Value), cancellationToken);
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);
        var concessions = await _context.FeeConcessions.AsNoTracking()
            .Where(c => c.CampusId == campusId && c.Status == FeeConcessionStatus.Approved && c.ValidFrom <= periodEnd && c.ValidTo >= periodStart)
            .Select(c => new { c.Id, c.StudentUserDetailsId, c.DiscountType, c.Value })
            .ToListAsync(cancellationToken);
        var concessionIds = concessions.Select(c => c.Id).ToList();
        var namedHeads = await _context.FeeConcessionFeeHeads.AsNoTracking()
            .Where(h => concessionIds.Contains(h.FeeConcessionId))
            .Select(h => new { h.FeeConcessionId, h.FeeHeadId })
            .ToListAsync(cancellationToken);
        var headsByConcession = namedHeads.GroupBy(h => h.FeeConcessionId).ToDictionary(g => g.Key, g => g.Select(h => h.FeeHeadId).ToHashSet());
        var concessionsByStudent = concessions.GroupBy(c => c.StudentUserDetailsId).ToDictionary(
            g => g.Key,
            g => g.Select(c => new ConcessionTerms(c.Id, c.DiscountType, c.Value, headsByConcession.GetValueOrDefault(c.Id))).ToList());

        var created = 0;
        var skipped = 0;
        var issued = new List<FeeInvoice>();
        var dueDay = schedules.Count > 0 ? schedules.Min(s => s.DueDay) : TransportSeatCharges.DefaultDueDay;
        var transportFeeHeadId = seatCharges.Count > 0 ? await TransportSeatCharges.EnsureFeeHeadAsync(_context, schoolId, cancellationToken) : 0;
        var hostelFeeHeadId = boardingCharges.Count > 0 ? await HostelBoardingCharges.EnsureFeeHeadAsync(_context, schoolId, cancellationToken) : 0;
        var mealFeeHeadId = mealCharges.Count > 0 ? await HostelMealCharges.EnsureFeeHeadAsync(_context, schoolId, cancellationToken) : 0;
        var dueDate = new DateOnly(periodStart.Year, periodStart.Month, dueDay);
        var decimals = currency.CurrencyDecimals;
        var taxRates = await FeeTaxRates.LoadAsync(_context, currency.FeeTaxRate, cancellationToken);
        var pack = await _context.Schools.AsNoTracking().Where(s => s.Id == schoolId)
            .Select(s => new { s.CountryPackCode, s.CountryPackVersion })
            .SingleAsync(cancellationToken);
        var arrears = await FeeArrears.BeforeAsync(_context, period, students.Select(s => s.UserDetailsId), cancellationToken);

        foreach (var student in students)
        {
            if (billed.Contains(student.UserDetailsId))
            {
                skipped++;
                continue;
            }

            var mine = schedules.Where(s => ClassLevelMatch.Matches(student.ClassApplied, s.Level)).ToList();
            seatCharges.TryGetValue(student.UserDetailsId, out var seatFee);
            boardingCharges.TryGetValue(student.UserDetailsId, out var boardingFee);
            mealCharges.TryGetValue(student.UserDetailsId, out var mealFee);
            if (mine.Count == 0 && seatFee <= 0m && boardingFee <= 0m && mealFee <= 0m)
            {
                continue;
            }

            var rank = ranks.TryGetValue(student.UserDetailsId, out var r) ? r.Rank : 1;
            // Approved concessions (EDP-40) for the period, per fee line: the ones that name this line's fee head (or name none) apply.
            // Percentages add to the sibling discount and cap at 100; amounts are spent in order over the lines they apply to.
            var mineConcessions = concessionsByStudent.TryGetValue(student.UserDetailsId, out var cs) ? cs : [];
            var fixedRemaining = mineConcessions.Where(c => c.DiscountType == FeeDiscountType.Amount).ToDictionary(c => c.Id, c => c.Value);

            var lines = new List<FeeInvoiceLine>();
            foreach (var s in mine)
            {
                var lineConcessions = mineConcessions.Where(c => c.AppliesTo(s.FeeHeadId)).ToList();
                var concessionPct = lineConcessions.Where(c => c.DiscountType == FeeDiscountType.Percent).Sum(c => c.Value);
                var siblingPct = rank >= 2 ? s.SiblingDiscountPercent : 0m;
                var pct = Math.Min(100m, siblingPct + concessionPct);
                var discount = decimal.Round(s.Amount * pct / 100m, decimals, MidpointRounding.AwayFromZero);
                foreach (var fixedConcession in lineConcessions.Where(c => c.DiscountType == FeeDiscountType.Amount))
                {
                    var fixedHere = Math.Min(fixedRemaining[fixedConcession.Id], s.Amount - discount);
                    discount += fixedHere;
                    fixedRemaining[fixedConcession.Id] -= fixedHere;
                }

                lines.Add(FeeInvoiceLine.Create(schoolId, 0, s.FeeHeadId, s.Amount, discount, s.LateFeePerDay, s.LateFeeCap, taxRates.For(s.FeeHeadId), decimals));
            }

            // The student's transport seat, billed at its stop's monthly fee (EDP-71).
            if (seatFee > 0m)
            {
                lines.Add(FeeInvoiceLine.Create(schoolId, 0, transportFeeHeadId, seatFee, 0m, 0m, 0m, taxRates.For(transportFeeHeadId), decimals));
            }

            // The student's hostel bed, billed at its room's monthly rate (EDP-72).
            if (boardingFee > 0m)
            {
                lines.Add(FeeInvoiceLine.Create(schoolId, 0, hostelFeeHeadId, boardingFee, 0m, 0m, 0m, taxRates.For(hostelFeeHeadId), decimals));
            }

            // The student's meals at the hostel, at their building's monthly mess rate (EDP-72).
            if (mealFee > 0m)
            {
                lines.Add(FeeInvoiceLine.Create(schoolId, 0, mealFeeHeadId, mealFee, 0m, 0m, 0m, taxRates.For(mealFeeHeadId), decimals));
            }

            var number = $"INV-{Guid.NewGuid():N}"[..FeeInvoice.NumberMaxLength].ToUpperInvariant();
            var invoice = FeeInvoice.Issue(schoolId, campusId, student.UserDetailsId, year, period, dueDate, number, lines,
                new FeeBillingSnapshot(currency.FeeTaxRate, pack.CountryPackCode, pack.CountryPackVersion, arrears.GetValueOrDefault(student.UserDetailsId)));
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

    /// <summary>An approved concession valid in the period: its kind of discount, its value and the fee heads it names (none means all).</summary>
    private sealed record ConcessionTerms(int Id, FeeDiscountType DiscountType, decimal Value, HashSet<int>? FeeHeadIds)
    {
        public bool AppliesTo(int feeHeadId) => FeeHeadIds is null || FeeHeadIds.Count == 0 || FeeHeadIds.Contains(feeHeadId);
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
