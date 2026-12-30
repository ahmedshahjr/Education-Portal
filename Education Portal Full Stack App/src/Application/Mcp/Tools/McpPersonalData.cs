namespace EducationPortal.Application.Mcp.Tools;

/// <summary>How a tool writes personal data it may return (the matrix in docs/specs/mcp-v1-tool-catalog.md).</summary>
public static class McpPersonalData
{
    /// <summary>All but the last two characters as <c>*</c>.</summary>
    public static string? Mask(string? value) =>
        string.IsNullOrEmpty(value) ? null
        : value.Length <= 2 ? new string('*', value.Length)
        : new string('*', value.Length - 2) + value[^2..];

    public static string Name(string first, string? middle, string last) =>
        string.Join(' ', new[] { first, middle, last }.Where(part => !string.IsNullOrWhiteSpace(part)));
}
