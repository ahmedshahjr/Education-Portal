namespace EducationPortal.Domain.Enums;

/// <summary>
/// How the accountant closed a dual-payment conflict (EDP-22). Stored as its number with a lookup table, sent by name.
/// Never change or reuse a number. None of the choices moves money: both receipts and the credit to 2150 stay as they were;
/// a receipt that must be undone goes through the fee receipt reversal.
/// </summary>
public enum ConflictResolution
{
    /// <summary>The online payment stands. The campus receipt is kept as it was received.</summary>
    KeepCloudVersion = 1,

    /// <summary>The campus receipt stands. The online payment is kept as it was received.</summary>
    KeepCampusVersion = 2,

    /// <summary>The accountant checked the conflict and closed it, with a reason, without choosing a side.</summary>
    MarkResolved = 3,
}
