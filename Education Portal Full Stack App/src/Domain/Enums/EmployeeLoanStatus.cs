namespace EducationPortal.Domain.Enums;

/// <summary>Where an employee loan stands (EDP-58). The numbers are fixed; never reuse one.</summary>
public enum EmployeeLoanStatus
{
    /// <summary>Requested, waiting for a second person's decision.</summary>
    Pending = 1,

    /// <summary>Approved; its instalments are recovered through payroll.</summary>
    Active = 2,

    /// <summary>Refused by the second person.</summary>
    Rejected = 3,

    /// <summary>Every instalment has been recovered.</summary>
    Settled = 4,
}
