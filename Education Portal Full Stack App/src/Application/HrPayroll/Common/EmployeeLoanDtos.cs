using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>One instalment of an employee loan, as the schedule shows it (EDP-58).</summary>
public record EmployeeLoanInstallmentDto(int Number, DateOnly DueMonth, decimal Amount, bool IsRecovered);

/// <summary>One employee loan with its schedule and the balance still to recover (EDP-58).</summary>
public record EmployeeLoanDto(
    Guid Id,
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
