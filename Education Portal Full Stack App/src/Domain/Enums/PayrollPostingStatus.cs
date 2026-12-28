namespace EducationPortal.Domain.Enums;

/// <summary>Where an approved payroll run stands in the general ledger queue (EDP-59). The numbers are fixed; never reuse one.</summary>
public enum PayrollPostingStatus
{
    Pending = 1,
    Posted = 2,
    Failed = 3,
}
