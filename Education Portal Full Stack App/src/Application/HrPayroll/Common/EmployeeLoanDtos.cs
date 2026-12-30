using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>One instalment of an employee loan, as the schedule shows it (EDP-58).</summary>
/// <summary>
/// One instalment of an employee loan, as the schedule shows it (EDP-58). <paramref name="PayrollMonth"/> is the billing month of
/// the payroll run that deducts it (a draft run counts), or null when no run has picked it up yet.
/// </summary>
public record EmployeeLoanInstallmentDto(int Number, DateOnly DueMonth, decimal Amount, bool IsRecovered, DateOnly? PayrollMonth);

/// <summary>The early settlement or final-exit deduction of a loan (EDP-58). The note is left out of the borrower's own view.</summary>
public record EmployeeLoanAdjustmentDto(EmployeeLoanAdjustmentType Type, decimal Amount, DateOnly SettledOn, string? Note);

/// <summary>One employee loan with its schedule and the balance still to recover (EDP-58).</summary>
public record EmployeeLoanDto(
    Guid Id,
    string LoanNumber,
    Guid StaffId,
    string StaffName,
    Guid CampusId,
    decimal Principal,
    int InstallmentCount,
    DateOnly StartRecoveryMonth,
    string Reason,
    EmployeeLoanStatus Status,
    decimal RemainingBalance,
    IReadOnlyList<EmployeeLoanInstallmentDto> Installments,
    int CurrencyDecimals,
    EmployeeLoanAdjustmentDto? Adjustment);
