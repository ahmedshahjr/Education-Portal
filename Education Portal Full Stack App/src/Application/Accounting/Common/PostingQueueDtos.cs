using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>
/// One fee posting to the general ledger (EDP-46). <paramref name="Id"/> is the posting's public id, the event id. <paramref name="EventType"/> is
/// <c>Invoice</c> (a receivable) or <c>Receipt</c> (a cash receipt); <paramref name="Source"/> is the module that queued it. The voucher fields
/// are set once the posting is posted. The summary holds no personal data.
/// </summary>
public sealed record PostingQueueItemDto(
    Guid Id,
    string Source,
    string EventType,
    Guid CampusId,
    DateTimeOffset CreatedAt,
    decimal Amount,
    FeePostingStatus Status,
    int Attempts,
    string? LastError,
    string? VoucherNumber,
    Guid? VoucherId);
