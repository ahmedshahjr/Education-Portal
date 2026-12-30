namespace EducationPortal.Application.Mcp.Tools;

/// <summary>What a tool call returns: the tool's result, or an error code a client can act on. Never an internal message.</summary>
public sealed record McpToolOutcome(object? Payload, string? ErrorCode, IReadOnlyList<string> Fields)
{
    public bool IsError => ErrorCode is not null;

    public static McpToolOutcome Success(object result) => new(result, null, []);

    public static McpToolOutcome Error(string code, params string[] fields) => new(null, code, fields);
}

public static class McpErrorCodes
{
    public const string Forbidden = "FORBIDDEN";
    public const string ModuleNotEnabled = "MODULE_NOT_ENABLED";
    public const string NotFound = "NOT_FOUND";
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string UnknownTool = "UNKNOWN_TOOL";
    public const string Timeout = "TIMEOUT";
    public const string Failed = "FAILED";
}
