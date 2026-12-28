using System.Security.Cryptography;
using System.Text;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Secrets;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Infrastructure.Security;

/// <summary>
/// AES-256-GCM field encryption (ADR-006 for the key store). Stored form: base64 of nonce (12 bytes), tag (16 bytes)
/// and ciphertext. A missing or malformed key fails closed: nothing is stored or read in clear.
/// </summary>
public sealed class AeadFieldEncryptor(
    ISecretProvider secrets,
    ISecurityAuditLog auditLog) : IFieldEncryptor
{
    public const string KeySecretName = "field-encryption-key";

    private const int KeyBytes = 32;
    private const int NonceBytes = 12;
    private const int TagBytes = 16;

    public async Task<string> EncryptAsync(string plaintext, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plaintext);

        using var aes = await LoadKeyAsync(cancellationToken);
        var nonce = RandomNumberGenerator.GetBytes(NonceBytes);
        var data = Encoding.UTF8.GetBytes(plaintext);
        var cipher = new byte[data.Length];
        var tag = new byte[TagBytes];

        aes.Encrypt(nonce, data, cipher, tag);

        var packed = new byte[NonceBytes + TagBytes + cipher.Length];
        nonce.CopyTo(packed, 0);
        tag.CopyTo(packed, NonceBytes);
        cipher.CopyTo(packed, NonceBytes + TagBytes);
        return Convert.ToBase64String(packed);
    }

    public async Task<string> DecryptAsync(
        string ciphertext,
        string targetType,
        string recordId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetType);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordId);

        // Audit first: if the record cannot be written, the value is not returned (fail closed).
        await auditLog.WriteAsync(
            SecurityAuditEventType.FieldUnmasked,
            SecurityAuditOutcome.Success,
            targetType: targetType,
            targetId: recordId);

        using var aes = await LoadKeyAsync(cancellationToken);
        var packed = Convert.FromBase64String(ciphertext);
        if (packed.Length < NonceBytes + TagBytes)
        {
            throw new CryptographicException("The stored field value is malformed.");
        }

        var nonce = packed.AsSpan(0, NonceBytes);
        var tag = packed.AsSpan(NonceBytes, TagBytes);
        var cipher = packed.AsSpan(NonceBytes + TagBytes);
        var plain = new byte[cipher.Length];

        // Throws CryptographicException when the value was changed or the key is wrong.
        aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }

    private async Task<AesGcm> LoadKeyAsync(CancellationToken cancellationToken)
    {
        var encoded = await secrets.GetSecretAsync(SecretKey.Platform(KeySecretName), cancellationToken)
            ?? throw new ServiceUnavailableException("The field encryption key is not configured in the secret store.");

        var key = Convert.FromBase64String(encoded);
        if (key.Length != KeyBytes)
        {
            throw new ServiceUnavailableException("The field encryption key must be 32 bytes (AES-256).");
        }

        return new AesGcm(key, TagBytes);
    }
}
