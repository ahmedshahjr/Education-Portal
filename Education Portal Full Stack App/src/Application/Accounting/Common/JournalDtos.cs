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
    Guid? ReversesId);

/// <summary>One line of a voucher, with the account it posts to.</summary>
public sealed record JournalVoucherLineDto(Guid AccountId, string AccountCode, string AccountName, decimal Debit, decimal Credit);

/// <summary>A voucher with its lines.</summary>
public sealed record JournalVoucherDetailDto(JournalVoucherDto Voucher, IReadOnlyList<JournalVoucherLineDto> Lines);

/// <summary>One line as the user enters it: a leaf account with a debit or a credit.</summary>
public sealed record JournalLineInput(Guid AccountId, decimal Debit, decimal Credit);
