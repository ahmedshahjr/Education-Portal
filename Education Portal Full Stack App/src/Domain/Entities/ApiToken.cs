using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A personal access token that lets an external AI tool act as one account in one school over MCP (ADR-029). Only the hash of
/// the secret is kept, so the token itself can be shown once, when it is made. A token is never deleted: it is revoked, so
/// the list still shows what existed.
/// </summary>
public class ApiToken : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 100;
    public const int PrefixLength = 12;

    /// <summary>The length of a SHA-256 value written as hexadecimal.</summary>
    public const int HashLength = 64;

    public const int UserIdMaxLength = 450;

    public const int DefaultLifetimeDays = 30;

    public const int MaxLifetimeDays = 90;

    public const int MaxLivePerAccount = 5;

    public const int MaxLivePerSchool = 50;

    private ApiToken()
    {
        // For EF Core.
        Name = Prefix = SecretHash = UserId = string.Empty;
        CampusIds = [];
        Scopes = [];
    }

    public ApiToken(
        int schoolId,
        string userId,
        string name,
        string prefix,
        string secretHash,
        int ownerTokenVersion,
        IEnumerable<McpScope> scopes,
        IEnumerable<int> campusIds,
        DateTimeOffset expiresAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Trim().Length, NameMaxLength, nameof(name));
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
        ArgumentException.ThrowIfNullOrWhiteSpace(secretHash);

        SchoolId = schoolId;
        UserId = userId;
        Name = name.Trim();
        Prefix = prefix;
        SecretHash = secretHash;
        OwnerTokenVersion = ownerTokenVersion;
        Scopes = scopes.Distinct().Order().ToList();
        CampusIds = campusIds.Distinct().Order().ToList();
        ExpiresAt = expiresAt;
    }

    public int SchoolId { get; private set; }

    /// <summary>The account the token acts as. Its rights are checked on every call, so the token never holds more than they are.</summary>
    public string UserId { get; private set; }

    public string Name { get; private set; }

    /// <summary>The non-secret part that finds the token.</summary>
    public string Prefix { get; private set; }

    public string SecretHash { get; private set; }

    /// <summary>The owner's token version when the token was made; a later version ends the token (ADR-029).</summary>
    public int OwnerTokenVersion { get; private set; }

    /// <summary>What the token may read. It never grants a right its owner does not have.</summary>
    public List<McpScope> Scopes { get; private set; }

    public List<int> CampusIds { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? LastUsedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;

    /// <summary>Ends the token. Revoking twice keeps the first time.</summary>
    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;

    public void MarkUsed(DateTimeOffset now) => LastUsedAt = now;
}
