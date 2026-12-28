using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>
/// One account of the chart. <see cref="IsPostingLeaf"/> is true when the account has no children, the only kind that
/// takes postings (EDP-45). Ids are public ids (ENG-ID-02).
/// </summary>
public sealed record LedgerAccountDto(
    Guid Id,
    Guid? ParentId,
    int Tier,
    string Code,
    string Name,
    AccountType Type,
    bool IsSystemControl,
    bool IsActive,
    bool IsPostingLeaf,
    decimal Balance);
