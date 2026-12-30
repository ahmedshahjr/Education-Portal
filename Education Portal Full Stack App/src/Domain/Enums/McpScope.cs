namespace EducationPortal.Domain.Enums;

/// <summary>What an MCP access token may do (ADR-029). Sent over the API by name; the database keeps a flag, not this number.</summary>
public enum McpScope
{
    /// <summary>Read school data. Every token has it.</summary>
    Read = 1,

    /// <summary>Also prepare drafts that a person must finish in the portal.</summary>
    DraftWrite = 2,
}
