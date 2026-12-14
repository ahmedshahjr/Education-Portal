namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// Column-level encryption of sensitive personal fields (AES-256-GCM, SEC-CRYPTO rules). The key is read only from
/// the platform secret store (ADR-006). A value is only ever returned to a caller through <see cref="DecryptAsync"/>,
/// which requires the record it belongs to, so every unmasking read is audited with that record id (SEC-LOG-03).
/// </summary>
public interface IFieldEncryptor
{
    /// <summary>Encrypts a value with a fresh random nonce. The result is safe to store.</summary>
    Task<string> EncryptAsync(string plaintext, CancellationToken cancellationToken);

    /// <summary>
    /// Decrypts a stored value, failing when it was changed or the key does not match. Writes a
    /// <c>FieldUnmasked</c> security audit record first, so the value is never returned unaudited. The value itself
    /// is never logged or audited.
    /// </summary>
    /// <param name="ciphertext">The value as stored.</param>
    /// <param name="targetType">The kind of record the value belongs to, for example <c>Household</c>.</param>
    /// <param name="recordId">The public id of that record (ENG-ID-02). Never the value.</param>
    Task<string> DecryptAsync(string ciphertext, string targetType, string recordId, CancellationToken cancellationToken);
}
