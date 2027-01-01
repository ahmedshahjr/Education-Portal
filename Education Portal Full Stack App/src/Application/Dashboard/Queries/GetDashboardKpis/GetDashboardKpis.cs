using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Campuses.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Dashboard.Cards;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;

/// <summary>One campus's share of a KPI.</summary>
public sealed record KpiCampusValueDto(Guid CampusId, string CampusName, int Value);

/// <summary>
/// One live KPI card. <paramref name="Value"/> is the school-wide (or filtered campus) total; <paramref name="ByCampus"/> breaks it
/// down by the campuses the user may see.
/// </summary>
public sealed record KpiCardDto(string Key, ModuleCode Module, int Value, IReadOnlyList<KpiCampusValueDto> ByCampus);

/// <summary>One currency's total. Money is never added across currencies.</summary>
public sealed record KpiCurrencyTotalDto(string CurrencyCode, decimal Amount);

/// <summary>A money KPI card: one total per ISO 4217 currency, never summed across currencies.</summary>
public sealed record KpiMoneyCardDto(string Key, ModuleCode Module, IReadOnlyList<KpiCurrencyTotalDto> Totals);

/// <summary>The KPI cards the user may see. A card is omitted, never shown as zero, when its module is off or its right is missing.</summary>
public sealed record DashboardKpisDto(IReadOnlyList<KpiCardDto> Cards, IReadOnlyList<KpiMoneyCardDto> MoneyCards);

/// <summary>
/// The live KPI cards of the school dashboard (EDP-50). Read only, computed on the server from the database on every request,
/// never from mock data. Each card is checked on its own: a card needs its module to be on for the school (or for the filtered
/// campus) and the View right of that module in a campus the user is assigned to. A card the user cannot see is left out.
/// The master tenant has no school dashboard and gets no cards.
/// </summary>
public sealed record GetDashboardKpisQuery
{
    /// <summary>Only this campus. Optional; a campus the user may not view is refused.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>
    /// The first day of the period for the period-based cards (fees collected). Optional; without it the period is open at the start.
    /// Snapshot cards (students, staff) ignore the period.
    /// </summary>
    public DateOnly? FromDate { get; init; }

    /// <summary>The last day of the period for the period-based cards. Optional; without it the period is open at the end.</summary>
    public DateOnly? ToDate { get; init; }

    /// <summary>The card set to show. Optional; <see cref="DashboardView.All"/> by default. It never widens what the user may see.</summary>
    public DashboardView View { get; init; } = DashboardView.All;
}

public class GetDashboardKpisQueryValidator : AbstractValidator<GetDashboardKpisQuery>
{
    public GetDashboardKpisQueryValidator()
    {
        RuleFor(q => q.ToDate).Must((q, to) => to is null || q.FromDate is null || to >= q.FromDate);
    }
}

public class GetDashboardKpisQueryHandler
{
    public const string ActiveStudentsKey = "active-students";
    public const string ActiveStaffKey = "active-staff";
    public const string FeesCollectedKey = "fees-collected";
    public const string PendingLeavesKey = "pending-leaves";
    public const string ActiveEnrolmentsKey = "active-enrolments";
    public const string TodaysAbsencesKey = "todays-absences";
    public const string TeachingStaffKey = "teaching-staff";
    public const string NonTeachingStaffKey = "non-teaching-staff";
    public const string OpenEnquiriesKey = "open-enquiries";
    public const string DefaultersKey = FeeAgingCards.Days61PlusKey;
    public const string FeesBilledKey = "fees-billed";
    public const string AttendanceRateKey = "attendance-rate";
    public const string StaffAttendanceRateKey = "staff-attendance-rate";
    public const string CashBankKey = "cash-bank-position";
    public const string ProfitAndLossKey = "profit-and-loss";
    public const string PendingMarkSheetsKey = "pending-mark-sheets";
    public const string PendingConcessionsKey = "pending-concessions";

    /// <summary>The ledger codes of the cash and bank accounts, from the default chart of accounts.</summary>
    private const string CashCode = "1101";
    private const string BankCode = "1102";

    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly IModuleAccess _moduleAccess;
    private readonly ITenantLocaleSettings _locale;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _time;
    private readonly ClearanceExpiryCard _clearanceCard;
    private readonly FeeAgingCards _agingCards;
    private readonly FeeCollectionCards _collectionCards;
    private readonly FeeCollectionRateCard _collectionRateCard;
    private readonly PayoutDriftCard _payoutCard;

    public GetDashboardKpisQueryHandler(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        IModuleAccess moduleAccess,
        ITenantLocaleSettings locale,
        IIdentityService identityService,
        IUser user,
        TimeProvider time,
        ClearanceExpiryCard clearanceCard,
        FeeAgingCards agingCards,
        FeeCollectionCards collectionCards,
        FeeCollectionRateCard collectionRateCard,
        PayoutDriftCard payoutCard)
    {
        _clearanceCard = clearanceCard;
        _agingCards = agingCards;
        _collectionCards = collectionCards;
        _collectionRateCard = collectionRateCard;
        _payoutCard = payoutCard;
        _time = time;
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _moduleAccess = moduleAccess;
        _locale = locale;
        _identityService = identityService;
        _user = user;
    }

    public async Task<DashboardKpisDto> Handle(GetDashboardKpisQuery request, CancellationToken cancellationToken)
    {
        if (_tenant.IsMaster || await IsParentOrStudentAsync(cancellationToken))
        {
            return new DashboardKpisDto([], []);
        }

        var schoolId = _tenant.SchoolId;
        int? campusId = null;
        if (request.CampusId is { } campusPublicId)
        {
            campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            // Only campus membership is checked here. Each card checks its own module and right, so a user
            // without the Students right (for example an HR manager) still sees the cards they are allowed.
            await _campusAccess.EnsureCampusAsync(campusId.Value, cancellationToken);
        }

        var cards = new List<KpiCardDto>();
        var students = await ActiveStudentsCardAsync(schoolId, campusId, cancellationToken);
        if (students is not null)
        {
            cards.Add(students);
        }

        var staff = await ActiveStaffCardAsync(schoolId, campusId, cancellationToken);
        if (staff is not null)
        {
            cards.Add(staff);
        }

        var teaching = await StaffTrackCardAsync(TeachingStaffKey, StaffTrack.Teaching, schoolId, campusId, cancellationToken);
        if (teaching is not null)
        {
            cards.Add(teaching);
        }

        var nonTeaching = await StaffTrackCardAsync(NonTeachingStaffKey, StaffTrack.NonTeaching, schoolId, campusId, cancellationToken);
        if (nonTeaching is not null)
        {
            cards.Add(nonTeaching);
        }

        var openEnquiries = await OpenEnquiriesCardAsync(schoolId, campusId, cancellationToken);
        if (openEnquiries is not null)
        {
            cards.Add(openEnquiries);
        }

        var pendingLeaves = await PendingLeavesCardAsync(schoolId, campusId, cancellationToken);
        if (pendingLeaves is not null)
        {
            cards.Add(pendingLeaves);
        }

        var pendingMarkSheets = await PendingMarkSheetsCardAsync(schoolId, campusId, cancellationToken);
        if (pendingMarkSheets is not null)
        {
            cards.Add(pendingMarkSheets);
        }

        var pendingConcessions = await PendingConcessionsCardAsync(schoolId, campusId, cancellationToken);
        if (pendingConcessions is not null)
        {
            cards.Add(pendingConcessions);
        }

        var enrolments = await ActiveEnrolmentsCardAsync(schoolId, campusId, cancellationToken);
        if (enrolments is not null)
        {
            cards.Add(enrolments);
        }

        var absences = await TodaysAbsencesCardAsync(schoolId, campusId, cancellationToken);
        if (absences is not null)
        {
            cards.Add(absences);
        }

        var attendanceRate = await AttendanceRateCardAsync(schoolId, campusId, cancellationToken);
        if (attendanceRate is not null)
        {
            cards.Add(attendanceRate);
        }

        var staffAttendanceRate = await StaffAttendanceRateCardAsync(schoolId, campusId, cancellationToken);
        if (staffAttendanceRate is not null)
        {
            cards.Add(staffAttendanceRate);
        }

        var clearances = await _clearanceCard.BuildAsync(schoolId, campusId, cancellationToken);
        if (clearances is not null)
        {
            cards.Add(clearances);
        }

        var collectionRate = await _collectionRateCard.BuildAsync(schoolId, campusId, cancellationToken);
        if (collectionRate is not null)
        {
            cards.Add(collectionRate);
        }

        var moneyCards = new List<KpiMoneyCardDto>();
        var fees = await FeesCollectedCardAsync(schoolId, campusId, request.FromDate, request.ToDate, cancellationToken);
        if (fees is not null)
        {
            moneyCards.Add(fees);
        }

        moneyCards.AddRange(await _agingCards.BuildAsync(schoolId, campusId, cancellationToken));
        moneyCards.AddRange(await _collectionCards.BuildAsync(schoolId, campusId, cancellationToken));

        var billed = await FeesBilledCardAsync(schoolId, campusId, cancellationToken);
        if (billed is not null)
        {
            moneyCards.Add(billed);
        }

        var cashBank = await CashBankCardAsync(schoolId, campusId, request.ToDate, cancellationToken);
        if (cashBank is not null)
        {
            moneyCards.Add(cashBank);
        }

        var profitAndLoss = await ProfitAndLossCardAsync(schoolId, campusId, request.FromDate, request.ToDate, cancellationToken);
        if (profitAndLoss is not null)
        {
            moneyCards.Add(profitAndLoss);
        }

        var payoutDrift = await _payoutCard.BuildAsync(schoolId, campusId, request.ToDate, cancellationToken);
        if (payoutDrift is not null)
        {
            moneyCards.Add(payoutDrift);
        }

        return new DashboardKpisDto(
            cards.Where(c => InView(request.View, c.Key)).ToList(),
            moneyCards.Where(c => InView(request.View, c.Key)).ToList());
    }

    /// <summary>
    /// True when the signed-in account belongs to a parent or a student (EDP-115). Those accounts use the portal for their own
    /// children or their own record, so the school-wide counts and money totals of this dashboard are never shown to them, even
    /// when a role gives them the View right of a module.
    /// </summary>
    private async Task<bool> IsParentOrStudentAsync(CancellationToken cancellationToken)
    {
        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is not { } id)
        {
            return false;
        }

        return await _context.UserDetails.AsNoTracking()
            .AnyAsync(u => u.Id == id && (u.UserType == UserType.Parent || u.UserType == UserType.Student), cancellationToken);
    }

    /// <summary>
    /// Whether a card belongs to a view. The principal's view has students, staff, attendance, the approvals queue, the admissions
    /// funnel and the month's collection against its target; the accountant's has collections, aging, cash and payouts; the HR
    /// manager's has staff, leave and expiring clearances.
    /// </summary>
    public static bool InView(DashboardView view, string key) => view switch
    {
        DashboardView.Principal => key is ActiveStudentsKey or ActiveStaffKey or AttendanceRateKey or OpenEnquiriesKey
            or PendingMarkSheetsKey or PendingConcessionsKey or PendingLeavesKey
            or FeeCollectionCards.MonthCollectedKey or FeeCollectionCards.MonthTargetKey,
        DashboardView.Accountant => key is FeesCollectedKey or FeesBilledKey or CashBankKey or ProfitAndLossKey or PayoutDriftCard.Key
            or FeeCollectionCards.TodayCounterKey or FeeCollectionCards.TodayOnlineKey
            or FeeAgingCards.CurrentKey or FeeAgingCards.Days1To30Key or FeeAgingCards.Days31To60Key or FeeAgingCards.Days61PlusKey,
        DashboardView.HrManager => key is ActiveStaffKey or TeachingStaffKey or NonTeachingStaffKey or PendingLeavesKey
            or StaffAttendanceRateKey or ClearanceExpiryCard.Key,
        DashboardView.AcademicCoordinator => key is ActiveEnrolmentsKey or TodaysAbsencesKey or AttendanceRateKey,
        DashboardView.Admissions => key == OpenEnquiriesKey,
        _ => true,
    };

    /// <summary>
    /// Active enrolments (a student enrolled in a class counts once per class), in the campuses the user may view. Null when the
    /// Academic setup module is off or the user has no View right there.
    /// </summary>
    private Task<KpiCardDto?> ActiveEnrolmentsCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken) =>
        CampusCountCardAsync(
            ActiveEnrolmentsKey,
            ModuleCode.AcademicSetup,
            schoolId,
            campusId,
            allowed => from e in _context.Enrolments.AsNoTracking()
                       join o in _context.ClassOfferings.AsNoTracking() on e.ClassOfferingId equals o.Id
                       where e.Status == EnrolmentStatus.Active && (allowed == null || allowed.Contains(o.CampusId))
                       select o.CampusId,
            cancellationToken);

    /// <summary>
    /// Staff profiles on one track (teaching or non-teaching), in the campuses the user may view. Null when the Staff module is off
    /// or the user has no View right there.
    /// </summary>
    private Task<KpiCardDto?> StaffTrackCardAsync(string key, StaffTrack track, int schoolId, int? campusId, CancellationToken cancellationToken) =>
        CampusCountCardAsync(
            key,
            ModuleCode.Staff,
            schoolId,
            campusId,
            allowed => from p in _context.StaffProfiles.AsNoTracking()
                       where p.Track == track && (allowed == null || allowed.Contains(p.CampusId))
                       select p.CampusId,
            cancellationToken);

    /// <summary>
    /// Absent marks on today's attendance registers (UTC day, as the other day views use), in the campuses the user may view. Null
    /// when the Attendance module is off or the user has no View right there.
    /// </summary>
    private Task<KpiCardDto?> TodaysAbsencesCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        return CampusCountCardAsync(
            TodaysAbsencesKey,
            ModuleCode.Attendance,
            schoolId,
            campusId,
            allowed => from m in _context.AttendanceMarks.AsNoTracking()
                       join r in _context.AttendanceRegisters.AsNoTracking() on m.RegisterId equals r.Id
                       where m.Status == AttendanceStatus.Absent && r.Date == today && (allowed == null || allowed.Contains(r.CampusId))
                       select r.CampusId,
            cancellationToken);
    }

    /// <summary>
    /// Today's student attendance rate per campus: the marks Present or Late, as a percentage of all marks on today's registers
    /// (UTC day). Null when the Attendance module is off, the user has no View right there, or no register is marked today, so
    /// the card does not show a made-up number.
    /// </summary>
    private async Task<KpiCardDto?> AttendanceRateCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        if (!await _moduleAccess.HasModuleAsync(schoolId, ModuleCode.Attendance, campusId, cancellationToken))
        {
            return null;
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken))?.ToList();
        if (allowed is { Count: 0 })
        {
            return null;
        }

        var today = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        var perCampus = await (from m in _context.AttendanceMarks.AsNoTracking()
                               join r in _context.AttendanceRegisters.AsNoTracking() on m.RegisterId equals r.Id
                               join c in _context.Campuses.AsNoTracking() on r.CampusId equals c.Id
                               where r.Date == today
                                   && (allowed == null || allowed.Contains(r.CampusId))
                                   && (campusId == null || r.CampusId == campusId)
                               group m by new { c.PublicId, c.Name } into g
                               orderby g.Key.Name
                               select new
                               {
                                   g.Key.PublicId,
                                   g.Key.Name,
                                   Total = g.Count(),
                                   Present = g.Count(m => m.Status == AttendanceStatus.Present || m.Status == AttendanceStatus.Late),
                               })
            .ToListAsync(cancellationToken);

        if (perCampus.Count == 0)
        {
            return null;
        }

        var byCampus = perCampus
            .Select(v => new KpiCampusValueDto(v.PublicId, v.Name, (int)Math.Round(100.0 * v.Present / v.Total, MidpointRounding.AwayFromZero)))
            .ToList();
        var total = perCampus.Sum(v => v.Total);
        var present = perCampus.Sum(v => v.Present);
        var overall = (int)Math.Round(100.0 * present / total, MidpointRounding.AwayFromZero);

        return new KpiCardDto(AttendanceRateKey, ModuleCode.Attendance, overall, byCampus);
    }

    /// <summary>
    /// Today's staff attendance rate per campus: the staff marks Present or Late, as a percentage of all staff marks today (UTC day).
    /// Null when the HR and payroll module is off, the user has no View right there, or no staff attendance is marked today.
    /// </summary>
    private async Task<KpiCardDto?> StaffAttendanceRateCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        if (!await _moduleAccess.HasModuleAsync(schoolId, ModuleCode.HrPayroll, campusId, cancellationToken))
        {
            return null;
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.HrPayroll, AccessRight.View, cancellationToken))?.ToList();
        if (allowed is { Count: 0 })
        {
            return null;
        }

        var today = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        var perCampus = await (from a in _context.StaffAttendances.AsNoTracking()
                               join c in _context.Campuses.AsNoTracking() on a.CampusId equals c.Id
                               where a.Date == today
                                   && (allowed == null || allowed.Contains(a.CampusId))
                                   && (campusId == null || a.CampusId == campusId)
                               group a by new { c.PublicId, c.Name } into g
                               orderby g.Key.Name
                               select new
                               {
                                   g.Key.PublicId,
                                   g.Key.Name,
                                   Total = g.Count(),
                                   Present = g.Count(a => a.Status == StaffAttendanceStatus.Present || a.Status == StaffAttendanceStatus.Late),
                               })
            .ToListAsync(cancellationToken);

        if (perCampus.Count == 0)
        {
            return null;
        }

        var byCampus = perCampus
            .Select(v => new KpiCampusValueDto(v.PublicId, v.Name, (int)Math.Round(100.0 * v.Present / v.Total, MidpointRounding.AwayFromZero)))
            .ToList();
        var total = perCampus.Sum(v => v.Total);
        var present = perCampus.Sum(v => v.Present);
        var overall = (int)Math.Round(100.0 * present / total, MidpointRounding.AwayFromZero);

        return new KpiCardDto(StaffAttendanceRateKey, ModuleCode.HrPayroll, overall, byCampus);
    }

    /// <summary>
    /// Admission enquiries still open (not yet enrolled or closed), in the campuses the user may view. Null when the Admissions module
    /// is off for the school or the user has no View right there.
    /// </summary>
    private Task<KpiCardDto?> OpenEnquiriesCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken) =>
        CampusCountCardAsync(
            OpenEnquiriesKey,
            ModuleCode.Admissions,
            schoolId,
            campusId,
            allowed => from e in _context.AdmissionEnquiries.AsNoTracking()
                       where e.Status != EnquiryStatus.Enrolled && e.Status != EnquiryStatus.Closed && e.Status != EnquiryStatus.Rejected && (allowed == null || allowed.Contains(e.CampusId))
                       select e.CampusId,
            cancellationToken);

    /// <summary>
    /// Staff leave applications waiting for the Principal's decision, in the campuses the user may view. Null when the HR and payroll
    /// module is off for the school or the user has no View right there. A decided application is not counted.
    /// </summary>
    private Task<KpiCardDto?> PendingLeavesCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken) =>
        CampusCountCardAsync(
            PendingLeavesKey,
            ModuleCode.HrPayroll,
            schoolId,
            campusId,
            allowed => from l in _context.LeaveApplications.AsNoTracking()
                       where l.Status == LeaveStatus.Pending && (allowed == null || allowed.Contains(l.CampusId))
                       select l.CampusId,
            cancellationToken);

    /// <summary>Mark sheets submitted and waiting for the Principal's approval, per campus (EDP-50 approvals queue). Null when the Exams module is off or the user has no View right.</summary>
    private Task<KpiCardDto?> PendingMarkSheetsCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken) =>
        CampusCountCardAsync(
            PendingMarkSheetsKey,
            ModuleCode.Exams,
            schoolId,
            campusId,
            allowed => from m in _context.MarkSheets.AsNoTracking()
                       where m.Status == MarkSheetStatus.Submitted && (allowed == null || allowed.Contains(m.CampusId))
                       select m.CampusId,
            cancellationToken);

    /// <summary>Fee concessions waiting for a decision, per campus (EDP-50 approvals queue). Null when the Fees module is off or the user has no View right.</summary>
    private Task<KpiCardDto?> PendingConcessionsCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken) =>
        CampusCountCardAsync(
            PendingConcessionsKey,
            ModuleCode.Fees,
            schoolId,
            campusId,
            allowed => from c in _context.FeeConcessions.AsNoTracking()
                       where c.Status == FeeConcessionStatus.Pending && (allowed == null || allowed.Contains(c.CampusId))
                       select c.CampusId,
            cancellationToken);

    /// <summary>
    /// One count card for a module: each row is one campus id from <paramref name="rowsOf"/>, narrowed to the user's campuses and to the
    /// filtered campus. Null when the module is off for the school (or the filtered campus) or the user may view no campus of it.
    /// </summary>
    private async Task<KpiCardDto?> CampusCountCardAsync(
        string key, ModuleCode module, int schoolId, int? campusId, Func<List<int>?, IQueryable<int>> rowsOf, CancellationToken cancellationToken)
    {
        if (!await _moduleAccess.HasModuleAsync(schoolId, module, campusId, cancellationToken))
        {
            return null;
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(module, AccessRight.View, cancellationToken))?.ToList();
        if (allowed is { Count: 0 })
        {
            return null;
        }

        var rows = rowsOf(allowed).Where(id => campusId == null || id == campusId);
        var byCampus = await (from id in rows
                              join c in _context.Campuses.AsNoTracking() on id equals c.Id
                              group c by new { c.PublicId, c.Name } into g
                              orderby g.Key.Name
                              select new KpiCampusValueDto(g.Key.PublicId, g.Key.Name, g.Count()))
            .ToListAsync(cancellationToken);

        return new KpiCardDto(key, module, byCampus.Sum(v => v.Value), byCampus);
    }

    /// <summary>
    /// Net fees billed on every invoice that is not voided (net of discounts, plus late fines), in the school currency, in the
    /// campuses the user may view. Not limited to a period, so it is not compared to the collected card's period on screen.
    /// </summary>
    /// <summary>
    /// The cash and bank balance at the end of the period (or today when no end is given), from the posted ledger of the campuses the
    /// user may view. Null when the Accounting module is off, the user has no View right there, or the school has no currency.
    /// </summary>
    private async Task<KpiMoneyCardDto?> CashBankCardAsync(int schoolId, int? campusId, DateOnly? to, CancellationToken cancellationToken)
    {
        var allowed = await AccountingViewAsync(schoolId, campusId, cancellationToken);
        if (allowed is null)
        {
            return null;
        }

        var currency = (await _locale.GetAsync(cancellationToken)).CurrencyCode;
        if (currency is null)
        {
            return null;
        }

        var entries = LedgerScope.PostedEntries(_context, schoolId, allowed.Campuses, campusId);
        if (to is { } end)
        {
            entries = entries.Where(e => e.EntryDate <= end);
        }

        var amount = await (from l in _context.JournalLines.AsNoTracking()
                            join e in entries on l.JournalEntryId equals e.Id
                            join a in _context.LedgerAccounts.AsNoTracking() on l.LedgerAccountId equals a.Id
                            where l.SchoolId == schoolId && (a.Code == CashCode || a.Code == BankCode)
                            select l.Debit - l.Credit)
            .SumAsync(cancellationToken);

        return new KpiMoneyCardDto(CashBankKey, ModuleCode.Accounting, [new KpiCurrencyTotalDto(currency, amount)]);
    }

    /// <summary>
    /// The net profit for the period: income less expenses, as the financial statement shows it, from the posted ledger of the
    /// campuses the user may view. Null under the same conditions as the cash and bank card.
    /// </summary>
    private async Task<KpiMoneyCardDto?> ProfitAndLossCardAsync(int schoolId, int? campusId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var allowed = await AccountingViewAsync(schoolId, campusId, cancellationToken);
        if (allowed is null)
        {
            return null;
        }

        var currency = (await _locale.GetAsync(cancellationToken)).CurrencyCode;
        if (currency is null)
        {
            return null;
        }

        var entries = LedgerScope.PostedEntries(_context, schoolId, allowed.Campuses, campusId);
        if (from is { } start)
        {
            entries = entries.Where(e => e.EntryDate >= start);
        }

        if (to is { } end)
        {
            entries = entries.Where(e => e.EntryDate <= end);
        }

        // Income rows and expense rows: an income account's natural balance is credit minus debit, an expense's is debit minus
        // credit, so the profit is the sum of credit minus debit over both kinds of account.
        var profit = await (from l in _context.JournalLines.AsNoTracking()
                            join e in entries on l.JournalEntryId equals e.Id
                            join a in _context.LedgerAccounts.AsNoTracking() on l.LedgerAccountId equals a.Id
                            where l.SchoolId == schoolId && (a.Type == AccountType.Income || a.Type == AccountType.Expense)
                            select l.Credit - l.Debit)
            .SumAsync(cancellationToken);

        return new KpiMoneyCardDto(ProfitAndLossKey, ModuleCode.Accounting, [new KpiCurrencyTotalDto(currency, profit)]);
    }

    /// <summary>
    /// The campuses the Accounting module's View right covers for this request, or null when the module is off for the school or
    /// the user has no View right in any campus. Its Campuses are null when every campus is allowed.
    /// </summary>
    private async Task<AccountingScope?> AccountingViewAsync(int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        if (!await _moduleAccess.HasModuleAsync(schoolId, ModuleCode.Accounting, campusId, cancellationToken))
        {
            return null;
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Accounting, AccessRight.View, cancellationToken))?.ToList();
        if (allowed is { Count: 0 })
        {
            return null;
        }

        return new AccountingScope(allowed);
    }

    private sealed record AccountingScope(IReadOnlyCollection<int>? Campuses);

    private async Task<KpiMoneyCardDto?> FeesBilledCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        if (!await _moduleAccess.HasModuleAsync(schoolId, ModuleCode.Fees, campusId, cancellationToken))
        {
            return null;
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken))?.ToList();
        if (allowed is { Count: 0 })
        {
            return null;
        }

        var currency = (await _locale.GetAsync(cancellationToken)).CurrencyCode;
        if (currency is null)
        {
            return null;
        }

        var billed = await _context.FeeInvoices.AsNoTracking()
            .Where(i => i.Status != FeeInvoiceStatus.Voided)
            .Where(i => allowed == null || allowed.Contains(i.CampusId))
            .Where(i => campusId == null || i.CampusId == campusId)
            .SumAsync(i => (decimal?)(i.Net + i.LateFine), cancellationToken) ?? 0m;

        return new KpiMoneyCardDto(FeesBilledKey, ModuleCode.Fees, [new KpiCurrencyTotalDto(currency, billed)]);
    }

    private async Task<KpiMoneyCardDto?> FeesCollectedCardAsync(
        int schoolId, int? campusId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        if (!await _moduleAccess.HasModuleAsync(schoolId, ModuleCode.Fees, campusId, cancellationToken))
        {
            return null;
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken))?.ToList();
        if (allowed is { Count: 0 })
        {
            return null;
        }

        var currency = (await _locale.GetAsync(cancellationToken)).CurrencyCode;
        if (currency is null)
        {
            return null;
        }

        var receipts = _context.FeeReceipts.AsNoTracking()
            .Where(r => allowed == null || allowed.Contains(r.CampusId))
            .Where(r => campusId == null || r.CampusId == campusId)
            .Where(r => from == null || r.ReceivedOn >= from)
            .Where(r => to == null || r.ReceivedOn <= to);

        var received = await receipts.SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;
        var reversed = await (from v in _context.FeeReceiptReversals.AsNoTracking()
                              join r in receipts on v.FeeReceiptId equals r.Id
                              select v.Amount).SumAsync(a => (decimal?)a, cancellationToken) ?? 0m;

        return new KpiMoneyCardDto(
            FeesCollectedKey,
            ModuleCode.Fees,
            [new KpiCurrencyTotalDto(currency, received - reversed)]);
    }

    /// <summary>Active students with a membership in a campus the user may view. Null when the card is not visible to the user.</summary>
    private async Task<KpiCardDto?> ActiveStudentsCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        if (!await _moduleAccess.HasModuleAsync(schoolId, ModuleCode.Students, campusId, cancellationToken))
        {
            return null;
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Students, AccessRight.View, cancellationToken))?.ToList();
        if (allowed is { Count: 0 })
        {
            return null;
        }

        // A student counts once in the total, even when enrolled in several campuses of the user's view.
        var total = await _context.StudentProfiles.AsNoTracking()
            .Where(p => p.Status == StudentStatus.Active)
            .Where(p => _context.UserCampuses.Any(uc =>
                uc.UserDetailsId == p.UserDetailsId
                && (allowed == null || allowed.Contains(uc.CampusId))
                && (campusId == null || uc.CampusId == campusId)))
            .CountAsync(cancellationToken);

        var byCampus = await (from uc in _context.UserCampuses.AsNoTracking()
                              join p in _context.StudentProfiles.AsNoTracking() on uc.UserDetailsId equals p.UserDetailsId
                              join c in _context.Campuses.AsNoTracking() on uc.CampusId equals c.Id
                              where p.Status == StudentStatus.Active
                                  && (allowed == null || allowed.Contains(uc.CampusId))
                                  && (campusId == null || uc.CampusId == campusId)
                              group c by new { c.PublicId, c.Name } into g
                              orderby g.Key.Name
                              select new KpiCampusValueDto(g.Key.PublicId, g.Key.Name, g.Count()))
            .ToListAsync(cancellationToken);

        return new KpiCardDto(ActiveStudentsKey, ModuleCode.Students, total, byCampus);
    }

    /// <summary>Staff profiles (teaching and non-teaching) in a campus the user may view. Null when the card is not visible to the user.</summary>
    private async Task<KpiCardDto?> ActiveStaffCardAsync(int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        if (!await _moduleAccess.HasModuleAsync(schoolId, ModuleCode.Staff, campusId, cancellationToken))
        {
            return null;
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Staff, AccessRight.View, cancellationToken))?.ToList();
        if (allowed is { Count: 0 })
        {
            return null;
        }

        var staff = _context.StaffProfiles.AsNoTracking()
            .Where(p => allowed == null || allowed.Contains(p.CampusId))
            .Where(p => campusId == null || p.CampusId == campusId);

        // The total is the sum of the breakdown, so staff left on a removed campus are in neither.
        var byCampus = await (from p in staff
                              join c in _context.Campuses.AsNoTracking() on p.CampusId equals c.Id
                              group c by new { c.PublicId, c.Name } into g
                              orderby g.Key.Name
                              select new KpiCampusValueDto(g.Key.PublicId, g.Key.Name, g.Count()))
            .ToListAsync(cancellationToken);

        return new KpiCardDto(ActiveStaffKey, ModuleCode.Staff, byCampus.Sum(v => v.Value), byCampus);
    }
}
