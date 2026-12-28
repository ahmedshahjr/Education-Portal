using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>One instalment of an employee loan, as the schedule shows it (EDP-58).</summary>
/// <summary>
/// One instalment of an employee loan, as the schedule shows it (EDP-58). <paramref name="PayrollMonth"/> is the billing month of
/// the payroll run that deducts it (a draft run counts), or null when no run has picked it up yet.
/// </summary>
public record EmployeeLoanInstallmentDto(int Number, DateOnly DueMonth, decimal Amount, bool IsRecovered, DateOnly? PayrollMonth);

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
    IReadOnlyList<EmployeeLoanInstallmentDto> Installments);
