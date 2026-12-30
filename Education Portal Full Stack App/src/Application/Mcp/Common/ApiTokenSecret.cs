using System.Security.Cryptography;
using System.Text;

namespace EducationPortal.Application.Mcp.Common;

/// <summary>
/// The text of an access token, <c>ep_mcp_&lt;school&gt;_&lt;prefix&gt;_&lt;secret&gt;</c> (ADR-029). The secret is 256 random bits,
/// so a plain SHA-256 of it is stored: there is nothing to guess for a slow password hash to protect.
/// </summary>
public static class ApiTokenSecret
{
    private const string Lead = "ep_mcp_";
    private const int SchoolLength = 32;
    private const int PrefixLength = Domain.Entities.ApiToken.PrefixLength;
    private const int SecretLength = 64;

    public static (string Token, string Prefix, string SecretHash) Create(Guid schoolPublicId)
    {
        var prefix = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(PrefixLength / 2));
        var secret = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(SecretLength / 2));
        return ($"{Lead}{schoolPublicId:N}_{prefix}_{secret}", prefix, Hash(secret));
    }

    public static string Hash(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>True when the secret has the stored hash, compared in constant time.</summary>
    public static bool Matches(string secret, string secretHash) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Hash(secret)), Encoding.UTF8.GetBytes(secretHash));

    /// <summary>Splits a token. False for anything that is not shaped like one.</summary>
    public static bool TryParse(string? token, out Guid schoolPublicId, out string prefix, out string secret)
    {
        schoolPublicId = default;
        prefix = secret = string.Empty;

        if (token is null || !token.StartsWith(Lead, StringComparison.Ordinal))
        {
            return false;
        }

        var parts = token[Lead.Length..].Split('_');
        if (parts.Length != 3 || parts[0].Length != SchoolLength || parts[1].Length != PrefixLength || parts[2].Length != SecretLength
            || !Guid.TryParseExact(parts[0], "N", out schoolPublicId))
        {
            return false;
        }

        prefix = parts[1];
        secret = parts[2];
        return true;
    }
}
