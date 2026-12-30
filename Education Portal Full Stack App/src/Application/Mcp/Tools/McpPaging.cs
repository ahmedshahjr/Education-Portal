namespace EducationPortal.Application.Mcp.Tools;

/// <summary>The paging arguments of a list tool.</summary>
public class McpPageInput
{
    public int? Page { get; init; }

    public int? PageSize { get; init; }
}

public sealed record McpPage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

/// <summary>Cuts one page out of a list (ADR-029 tool catalog, section 2).</summary>
public static class McpPaging
{
    public const int MaxPageSize = 50;
    public const int DefaultPageSize = 20;

    public static McpPage<TItem> Page<TRow, TItem>(
        IReadOnlyList<TRow> rows,
        McpPageInput input,
        Func<TRow, TItem> map,
        int maxPageSize = MaxPageSize,
        int defaultPageSize = DefaultPageSize)
    {
        var page = input.Page ?? 1;
        var size = input.PageSize ?? defaultPageSize;
        if (page < 1)
        {
            throw McpArguments.Invalid("page");
        }

        if (size < 1 || size > maxPageSize)
        {
            throw McpArguments.Invalid("pageSize");
        }

        var skip = (int)Math.Min((long)(page - 1) * size, rows.Count);
        return new McpPage<TItem>([.. rows.Skip(skip).Take(size).Select(map)], page, size, rows.Count);
    }
}
