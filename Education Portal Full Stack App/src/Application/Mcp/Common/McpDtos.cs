using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Common;

/// <summary>Where a token stands now.</summary>
public enum ApiTokenState
{
    Active = 1,
    Expired = 2,
    Revoked = 3,
}

public sealed record ApiTokenDto(
    Guid Id,
    string Name,
    string Prefix,
    string OwnerName,
    IReadOnlyList<McpScope> Scopes,
    IReadOnlyList<Guid> CampusIds,
    DateTimeOffset Created,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? LastUsedAt,
    ApiTokenState State);

/// <summary>The new token. <see cref="Token"/> is shown this once and cannot be read again.</summary>
public sealed record CreatedApiTokenDto(Guid Id, string Token, DateTimeOffset ExpiresAt);

/// <summary>The switches as one school sees them.</summary>
public sealed record McpStatusDto(bool SchoolEnabled, bool GlobalEnabled, bool Blocked);

public sealed record McpSchoolAccessDto(Guid SchoolId, string Name, bool SchoolEnabled, bool Blocked);

/// <summary>The switches as the master tenant sees them.</summary>
public sealed record McpPlatformDto(bool GlobalEnabled, IReadOnlyList<McpSchoolAccessDto> Schools);
