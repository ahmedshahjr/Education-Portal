namespace EducationPortal.Application.Accounting.Common;

/// <summary>An account of the chart as the statement tree needs it.</summary>
public sealed record StatementAccount(int Id, int? ParentId, Guid PublicId, string Code, string Name, AccountType Type, int Tier);

/// <summary>
/// Arranges statement rows as the chart's tree (EDP-47): each parent of a listed account gets a group row that adds up its
/// accounts, placed above them. Group rows repeat amounts already in the rows below, so totals never include them.
/// </summary>
public static class StatementTree
{
    public static IReadOnlyList<FinancialStatementRowDto> Arrange(
        IReadOnlyList<StatementAccount> chart,
        IReadOnlyDictionary<Guid, FinancialStatementRowDto> leaves)
    {
        var children = chart.ToLookup(a => a.ParentId);
        return children[null].OrderBy(a => a.Code, StringComparer.Ordinal).SelectMany(root => Branch(root, children, leaves)).ToList();
    }

    private static List<FinancialStatementRowDto> Branch(
        StatementAccount account,
        ILookup<int?, StatementAccount> children,
        IReadOnlyDictionary<Guid, FinancialStatementRowDto> leaves)
    {
        var below = children[account.Id]
            .OrderBy(a => a.Code, StringComparer.Ordinal)
            .SelectMany(child => Branch(child, children, leaves))
            .ToList();
        leaves.TryGetValue(account.PublicId, out var own);
        if (below.Count == 0)
        {
            return own is null ? [] : [own];
        }

        // Only the rows one level down are added up: each of them already holds what is under it.
        var parts = below.Where(r => r.Tier == account.Tier + 1).ToList();
        if (own is not null)
        {
            parts.Add(own);
        }

        var group = new FinancialStatementRowDto(
            account.PublicId,
            account.Code,
            account.Name,
            account.Type,
            account.Tier,
            parts.Sum(r => r.Debit),
            parts.Sum(r => r.Credit),
            parts.Sum(r => r.Balance),
            parts.Sum(r => r.ComparativeBalance),
            IsGroup: true);
        return [group, .. below];
    }
}
