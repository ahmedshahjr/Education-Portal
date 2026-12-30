using System.Security.Cryptography;
using System.Text;

namespace EducationPortal.Application.Mcp.Tools;

/// <summary>The row id a token's idempotency key stands for, so a retried write finds what the first try made.</summary>
public static class McpIdempotency
{
    public const int KeyMinLength = 8;
    public const int KeyMaxLength = 100;

    public static Guid RowId(Guid tokenId, string tool, string key)
    {
        if (key.Length < KeyMinLength || key.Length > KeyMaxLength)
        {
            throw McpArguments.Invalid("idempotencyKey");
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{tokenId:N}:{tool}:{key}"));
        return new Guid(hash.AsSpan(0, 16));
    }
}
