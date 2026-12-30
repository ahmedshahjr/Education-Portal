using System.Text.Json.Serialization;

namespace EducationPortal.Domain.Enums;

/// <summary>What an MCP access token may do (ADR-029). Sent over the API by name; the database keeps a flag, not this number.</summary>
public enum McpScope
{
    [JsonStringEnumMemberName("mcp:read")]
    Read = 1,

    [JsonStringEnumMemberName("mcp:students:read")]
    StudentsRead = 2,

    [JsonStringEnumMemberName("mcp:finance:read")]
    FinanceRead = 3,

    /// <summary>Reserved for draft tools; refused until they ship (ADR-029).</summary>
    [JsonStringEnumMemberName("mcp:write:draft")]
    WriteDraft = 4,
}
