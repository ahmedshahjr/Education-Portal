using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>A voucher in a list. Ids are public ids (ENG-ID-02). <see cref="ReversesId"/> names the entry this one reverses.</summary>
public sealed record JournalVoucherDto(
    Guid Id,
    string Number,
    VoucherType Type,
    DateOnly EntryDate,
    Guid CampusId,
    string Narration,
    decimal Amount,
    JournalSource Source,
    JournalStatus Status,
    Guid? ReversesId,
    DateTimeOffset? ApprovedAt);

/// <summary>One line of a voucher, with the account it posts to.</summary>
public sealed record JournalVoucherLineDto(Guid AccountId, string AccountCode, string AccountName, decimal Debit, decimal Credit);

/// <summary>
/// The audit trail of a voucher: when it was posted, the reason given for a reversal, and the reversing voucher if it was reversed
/// (EDP-45). Who posted or approved it is not shown: the user id is not a name.
/// <see cref="PostedByMe"/> lets the screen hide the approve button from the poster (EDP-90).
/// </summary>
public sealed record VoucherAuditDto(
    DateTimeOffset PostedAt,
    string? ReversalReason,
    Guid? ReversedByVoucherId,
    string? ReversedByNumber,
    DateTimeOffset? ReversedAt,
    bool PostedByMe);

/// <summary>A voucher with its lines and its audit trail.</summary>
public sealed record JournalVoucherDetailDto(JournalVoucherDto Voucher, IReadOnlyList<JournalVoucherLineDto> Lines, VoucherAuditDto Audit);

/// <summary>One line as the user enters it: a leaf account with a debit or a credit.</summary>
public sealed record JournalLineInput(Guid AccountId, decimal Debit, decimal Credit);
