using System.Security.Cryptography;
using System.Text;
using EducationPortal.Application.Sync.Commands.ApplySyncBatch;

namespace EducationPortal.Application.Sync.Common;

/// <summary>
/// The fingerprint of one offline operation (EDP-69). The ledger keeps it with the operation, so a replay of the same client
/// operation id that carries a different payload is refused instead of answered with the stored outcome.
/// </summary>
public static class SyncPayload
{
    /// <summary>The SHA-256 of the operation's fields, in hexadecimal. Fields are joined in a fixed order with a separator.</summary>
    public static string HashOf(SyncFeePaymentOperation operation)
    {
        var canonical = string.Join(
            '|',
            operation.InvoiceId.ToString("D"),
            operation.Amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
            operation.Method.ToString(),
            operation.ReceivedOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            operation.Reference ?? string.Empty);

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }
}
