namespace EducationPortal.Domain.Enums;

/// <summary>
/// The kinds of voucher (EDP-45): CPV cash payment, CRV cash receipt, BPV bank payment, BRV bank receipt, JV journal.
/// Stored as its number; its prefix in a voucher number comes from the Application layer.
/// </summary>
public enum VoucherType
{
    CashPayment = 1,
    CashReceipt = 2,
    BankPayment = 3,
    BankReceipt = 4,
    Journal = 5,
}
