namespace EducationPortal.Domain.Enums;

/// <summary>The state of a student fee invoice (EDP-41). Stored as numbers (ENG-ENUM-02): never change or reuse one.</summary>
public enum FeeInvoiceStatus
{
    Issued = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Overdue = 4,
    Voided = 5,
}
