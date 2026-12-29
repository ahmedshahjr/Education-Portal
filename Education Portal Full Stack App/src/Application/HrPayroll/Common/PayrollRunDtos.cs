using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// One payroll run as the list shows it (EDP-59). <c>CanApprove</c> is false for the preparer and for an approved run.
/// <c>PreparedByName</c> and <c>ApprovedByName</c> are the staff names of the two people, null when the account has no staff record.
/// </summary>
public record PayrollRunSummaryDto(
    Guid Id,
    Guid CampusId,
    DateOnly BillingMonth,
    PayrollRunStatus Status,
    int EmployeeCount,
    decimal TotalGross,
    decimal TotalDeductions,
    decimal TotalNet,
    bool CanApprove,
    DateTimeOffset? ApprovedAt,
    string? PreparedByName,
    string? ApprovedByName);

/// <summary>One staff member's pay line of a run (EDP-59). Allowances are always 0 until an allowance model exists.</summary>
public record PayrollLineDto(Guid StaffId, string StaffName, decimal Basic, decimal Allowances, decimal UnpaidLeave, decimal LoanDeductions, decimal NetPay, decimal StatutoryDeductions);

/// <summary>
/// One payroll run with every staff member's pay (EDP-59). <c>PostingStatus</c> and <c>GlVoucherId</c> are null until the ledger
/// job has picked the approved run up; <c>GlVoucherId</c> is the public id of the journal voucher once it is posted.
/// </summary>
public record PayrollRunDetailDto(
    Guid Id,
    Guid CampusId,
    DateOnly BillingMonth,
    PayrollRunStatus Status,
    decimal TotalGross,
    decimal TotalDeductions,
    decimal TotalNet,
    bool CanApprove,
    DateTimeOffset? ApprovedAt,
    IReadOnlyList<PayrollLineDto> Lines,
    PayrollPostingStatus? PostingStatus = null,
    Guid? GlVoucherId = null);
