namespace EducationPortal.Domain.Enums;

/// <summary>Where a monthly payroll run stands (EDP-59). The numbers are fixed; never reuse one.</summary>
public enum PayrollRunStatus
{
    /// <summary>Prepared by HR; waiting for a second person to approve it.</summary>
    Draft = 1,

    /// <summary>Approved: immutable. Its loan instalments are recovered and the run can no longer change.</summary>
    Approved = 2,

    /// <summary>Paid out: the bank transfer file was handed to the bank. Immutable like an approved run (EDP-59).</summary>
    Disbursed = 3,
}
