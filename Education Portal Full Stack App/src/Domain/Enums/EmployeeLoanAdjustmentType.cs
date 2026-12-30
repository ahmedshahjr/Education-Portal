namespace EducationPortal.Domain.Enums;

/// <summary>Why the rest of a loan was repaid outside its schedule (EDP-58). The numbers are fixed; never reuse one.</summary>
public enum EmployeeLoanAdjustmentType
{
    /// <summary>The borrower repaid the balance before the schedule ended.</summary>
    EarlySettlement = 1,

    /// <summary>The balance was taken from the final settlement of a staff member who is leaving.</summary>
    FinalExitDeduction = 2,
}
