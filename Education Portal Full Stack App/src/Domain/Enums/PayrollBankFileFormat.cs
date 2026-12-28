namespace EducationPortal.Domain.Enums;

/// <summary>The bank transfer file of a payroll run (EDP-59). Sent over the API by name.</summary>
public enum PayrollBankFileFormat
{
    /// <summary>The generic comma-separated file for banks without a country format.</summary>
    GlobalDefault = 1,
}
