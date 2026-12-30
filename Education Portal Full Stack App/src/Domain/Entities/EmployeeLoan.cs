using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A salary advance or loan for a staff member (EDP-58), recorded on the staff member's campus so campus access applies.
/// It is requested, then approved or rejected by a second person (the requester can never decide it, SEC-AUTHZ-09 dual
/// control). On approval it gets its monthly instalments: they add up to the exact principal in the school's currency, and
/// any rounding remainder goes on the first instalment. Owned by the school (SEC-AUTHZ-03). Never hard-deleted.
/// </summary>
public class EmployeeLoan : BaseAuditableEntity, ITenantOwned
{
    public const int MaxPrincipal = 10_000_000;
    public const int MaxInstallments = 120;
    public const int ReasonMaxLength = 500;
    public const int LoanNumberMaxLength = 20;

    private readonly List<EmployeeLoanInstallment> _installments = [];

    private EmployeeLoan()
    {
        // For EF Core.
        Reason = string.Empty;
        LoanNumber = string.Empty;
    }

    private EmployeeLoan(
        int schoolId,
        int campusId,
        int userDetailsId,
        decimal principal,
        int installmentCount,
        DateOnly startRecoveryMonth,
        string reason,
        string loanNumber,
        int currencyDecimals)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        UserDetailsId = userDetailsId;
        Principal = principal;
        InstallmentCount = installmentCount;
        StartRecoveryMonth = new DateOnly(startRecoveryMonth.Year, startRecoveryMonth.Month, 1);
        Reason = reason;
        LoanNumber = loanNumber;
        CurrencyDecimals = currencyDecimals;
        Status = EmployeeLoanStatus.Pending;
    }

    /// <summary>
    /// Records a loan request. The principal is rounded to the school's currency decimals and must be above zero and at most
    /// <see cref="MaxPrincipal"/>. The instalment count is 1 to <see cref="MaxInstallments"/>.
    /// </summary>
    public static EmployeeLoan Request(
        int schoolId,
        int campusId,
        int userDetailsId,
        decimal principal,
        int installmentCount,
        DateOnly startRecoveryMonth,
        string reason,
        string loanNumber,
        int currencyDecimals)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(loanNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);
        ArgumentOutOfRangeException.ThrowIfNegative(currencyDecimals);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(currencyDecimals, Country.MaxCurrencyDecimals, nameof(currencyDecimals));

        var rounded = decimal.Round(principal, currencyDecimals);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rounded, nameof(principal));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rounded, (decimal)MaxPrincipal, nameof(principal));
        ArgumentOutOfRangeException.ThrowIfLessThan(installmentCount, 1, nameof(installmentCount));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(installmentCount, MaxInstallments, nameof(installmentCount));

        if (!CanSplit(rounded, installmentCount, currencyDecimals))
        {
            throw new ArgumentException("The principal is too small to split into that many instalments.", nameof(principal));
        }

        var trimmed = reason.Trim();
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("A loan needs a reason.", nameof(reason));
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, ReasonMaxLength, nameof(reason));

        return new EmployeeLoan(schoolId, campusId, userDetailsId, rounded, installmentCount, startRecoveryMonth, trimmed, loanNumber, currencyDecimals);
    }

    /// <summary>Whether every instalment of the principal is above zero after rounding to the currency.</summary>
    public static bool CanSplit(decimal principal, int installmentCount, int currencyDecimals)
    {
        var (first, regular) = Split(decimal.Round(principal, currencyDecimals), installmentCount, currencyDecimals);
        return first > 0 && regular > 0;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    /// <summary>The staff member who borrows.</summary>
    public int UserDetailsId { get; private set; }

    public decimal Principal { get; private set; }

    public int InstallmentCount { get; private set; }

    /// <summary>The decimals of the school's currency that the schedule was rounded to.</summary>
    public int CurrencyDecimals { get; private set; }

    /// <summary>The first day of the first month the loan is recovered in.</summary>
    public DateOnly StartRecoveryMonth { get; private set; }

    public string Reason { get; private set; }

    /// <summary>The school's loan number, for example LN-NORTH-0001. Unique within the school (EDP-58).</summary>
    public string LoanNumber { get; private set; }

    public EmployeeLoanStatus Status { get; private set; }

    /// <summary>The second person who approved or rejected the loan. Never the requester.</summary>
    public string? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public IReadOnlyList<EmployeeLoanInstallment> Installments => _installments.AsReadOnly();

    /// <summary>The early settlement or final-exit deduction that closed the loan, if one did.</summary>
    public EmployeeLoanAdjustment? Adjustment { get; private set; }

    /// <summary>What is still to repay. A loan waiting for a decision has no schedule yet, so all of it is.</summary>
    public decimal OutstandingBalance => Status switch
    {
        EmployeeLoanStatus.Pending => Principal,
        EmployeeLoanStatus.Settled => 0,
        _ => _installments.Where(i => !i.IsRecovered).Sum(i => i.Amount),
    };

    /// <summary>
    /// Settles an active loan outside its schedule: the whole balance is recorded as one adjustment and the instalments stay
    /// as they are. The person who requested the loan can never record it.
    /// </summary>
    public void Settle(EmployeeLoanAdjustmentType type, DateOnly settledOn, string note, string recorderUserId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recorderUserId);
        if (Status != EmployeeLoanStatus.Active || OutstandingBalance <= 0)
        {
            throw new InvalidOperationException("Only an active loan with a balance can be settled.");
        }

        if (string.Equals(recorderUserId, CreatedBy, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The person who requested a loan cannot settle it.");
        }

        Adjustment = EmployeeLoanAdjustment.Create(SchoolId, type, OutstandingBalance, settledOn, note);
        Status = EmployeeLoanStatus.Settled;
    }

    /// <summary>Approves a pending loan and creates its instalments. The requester can never approve it.</summary>
    public void Approve(string deciderUserId, DateTimeOffset decidedAt)
    {
        Decide(EmployeeLoanStatus.Active, deciderUserId, decidedAt);
        BuildSchedule();
    }

    /// <summary>Rejects a pending loan. The requester can never reject it either.</summary>
    public void Reject(string deciderUserId, DateTimeOffset decidedAt)
    {
        Decide(EmployeeLoanStatus.Rejected, deciderUserId, decidedAt);
    }

    /// <summary>Marks an active loan settled once every instalment is recovered. Does nothing otherwise.</summary>
    public void SettleIfRecovered()
    {
        if (Status == EmployeeLoanStatus.Active && _installments.Count > 0 && _installments.TrueForAll(i => i.IsRecovered))
        {
            Status = EmployeeLoanStatus.Settled;
        }
    }

    private void Decide(EmployeeLoanStatus outcome, string deciderUserId, DateTimeOffset decidedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deciderUserId);
        if (Status != EmployeeLoanStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending loan can be decided.");
        }

        if (string.Equals(deciderUserId, CreatedBy, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The person who requested a loan cannot decide it.");
        }

        Status = outcome;
        DecidedBy = deciderUserId;
        DecidedAt = decidedAt;
    }

    /// <summary>
    /// Splits the principal into the first instalment and the regular ones. The regular instalment is the principal divided by
    /// the count, rounded to the currency. The first instalment takes the rest, so the instalments add up to the exact principal.
    /// </summary>
    private static (decimal First, decimal Regular) Split(decimal principal, int installmentCount, int currencyDecimals)
    {
        var regular = decimal.Round(principal / installmentCount, currencyDecimals);
        var first = principal - regular * (installmentCount - 1);
        return (first, regular);
    }

    private void BuildSchedule()
    {
        var (first, regular) = Split(Principal, InstallmentCount, CurrencyDecimals);

        for (var number = 1; number <= InstallmentCount; number++)
        {
            var due = StartRecoveryMonth.AddMonths(number - 1);
            var amount = number == 1 ? first : regular;
            _installments.Add(EmployeeLoanInstallment.Create(SchoolId, number, due, amount));
        }
    }
}
