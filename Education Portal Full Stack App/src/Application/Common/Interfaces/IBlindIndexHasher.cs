namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// A deterministic, tenant-salted index for finding a record by an encrypted value without storing it in clear
/// (ADR-026, SEC-CRYPTO rules). Only for fields that need an exact lookup: an index reveals equality.
/// </summary>
public interface IBlindIndexHasher
{
    /// <summary>
    /// HMAC-SHA256 of the value with the current school's salt, as 64 lowercase hex characters. The same school and
    /// input always give the same value; another school gives a different one.
    /// </summary>
    Task<string> HashAsync(string value, CancellationToken cancellationToken);
}
