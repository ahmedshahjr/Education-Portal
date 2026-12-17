using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Licensing.Common;

/// <summary>A lease whose signature and claims were checked. Only <see cref="LicenseLeaseVerifier"/> creates it.</summary>
public sealed record VerifiedLicenseLease(
    long SequenceNumber,
    string KeyId,
    Guid TenantPublicId,
    string? CountryPackCode,
    IReadOnlyList<ModuleCode> Modules,
    DateTimeOffset IssuedUtc,
    DateTimeOffset ExpiresUtc);

/// <summary>
/// Verifies an uploaded offline licence lease (EDP-21): a compact JWS signed with ES256 against a pinned public key, for
/// this school, with a sequence number above the stored one, and with the device clock not rolled back. The algorithm is
/// fixed to ES256, so no header can downgrade the check. Throws <see cref="LicenseLeaseRejectedException"/> with the reason.
/// </summary>
public sealed class LicenseLeaseVerifier(ILicenseVerificationKeys keys)
{
    /// <summary>The longest compact lease accepted. A real lease is a few hundred bytes.</summary>
    public const int MaxCompactLength = 16 * 1024;

    private const string RequiredAlgorithm = "ES256";
    private const int Es256SignatureLength = 64;

    public VerifiedLicenseLease Verify(
        string compact,
        Guid schoolPublicId,
        LicenseLease? current,
        DateTimeOffset? lastObserved,
        DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(compact) || compact.Length > MaxCompactLength)
        {
            throw Reject(LicenseLeaseRejectReason.Malformed);
        }

        var parts = compact.Trim().Split('.');
        if (parts.Length != 3 || parts.Any(string.IsNullOrEmpty))
        {
            throw Reject(LicenseLeaseRejectReason.Malformed);
        }

        var headerBytes = Decode(parts[0]);
        var payloadBytes = Decode(parts[1]);
        var signature = Decode(parts[2]);

        using var header = ParseJson(headerBytes);
        var algorithm = header.RootElement.TryGetProperty("alg", out var alg) && alg.ValueKind == JsonValueKind.String ? alg.GetString() : null;
        if (algorithm != RequiredAlgorithm)
        {
            throw Reject(LicenseLeaseRejectReason.AlgorithmNotAllowed);
        }

        if (!header.RootElement.TryGetProperty("kid", out var kidElement) || kidElement.ValueKind != JsonValueKind.String
            || kidElement.GetString() is not { Length: > 0 and <= LicenseLease.KeyIdMaxLength } keyId)
        {
            throw Reject(LicenseLeaseRejectReason.Malformed);
        }

        var key = keys.Find(keyId) ?? throw Reject(LicenseLeaseRejectReason.UnknownKey);

        // ES256 signatures are the fixed-size r || s concatenation (IEEE P1363), not DER.
        var signed = Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]);
        if (signature.Length != Es256SignatureLength || !key.VerifyData(signed, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
        {
            throw Reject(LicenseLeaseRejectReason.BadSignature);
        }

        using var payload = ParseJson(payloadBytes);
        var claims = ReadClaims(payload.RootElement);

        if (claims.TenantPublicId != schoolPublicId)
        {
            throw Reject(LicenseLeaseRejectReason.WrongTenant);
        }

        if (current is not null && claims.SequenceNumber <= current.SequenceNumber)
        {
            throw Reject(LicenseLeaseRejectReason.Replay);
        }

        if (LicenseRules.IsClockRolledBack(now, lastObserved))
        {
            throw Reject(LicenseLeaseRejectReason.ClockRollback);
        }

        return new VerifiedLicenseLease(
            claims.SequenceNumber,
            keyId,
            claims.TenantPublicId,
            claims.CountryPackCode,
            claims.Modules,
            claims.IssuedUtc,
            claims.ExpiresUtc);
    }

    private static (long SequenceNumber, Guid TenantPublicId, string? CountryPackCode, IReadOnlyList<ModuleCode> Modules, DateTimeOffset IssuedUtc, DateTimeOffset ExpiresUtc) ReadClaims(JsonElement root)
    {
        if (!TryString(root, "tenant_public_id", out var tenantText) || !Guid.TryParse(tenantText, out var tenantPublicId))
        {
            throw Reject(LicenseLeaseRejectReason.Malformed);
        }

        if (!root.TryGetProperty("sequence_number", out var sequence) || sequence.ValueKind != JsonValueKind.Number
            || !sequence.TryGetInt64(out var sequenceNumber) || sequenceNumber <= 0)
        {
            throw Reject(LicenseLeaseRejectReason.Malformed);
        }

        string? countryPackCode = null;
        if (root.TryGetProperty("country_pack_code", out var country) && country.ValueKind != JsonValueKind.Null)
        {
            if (country.ValueKind != JsonValueKind.String || country.GetString() is not { Length: > 0 and <= LicenseLease.CountryPackCodeMaxLength } code)
            {
                throw Reject(LicenseLeaseRejectReason.Malformed);
            }

            countryPackCode = code;
        }

        if (!root.TryGetProperty("entitled_modules", out var modules) || modules.ValueKind != JsonValueKind.Array)
        {
            throw Reject(LicenseLeaseRejectReason.Malformed);
        }

        var entitled = modules.EnumerateArray().Select(ParseModule).ToList();

        if (!TryTime(root, "issued_utc", out var issued) || !TryTime(root, "expires_utc", out var expires) || expires <= issued)
        {
            throw Reject(LicenseLeaseRejectReason.Malformed);
        }

        return (sequenceNumber, tenantPublicId, countryPackCode, entitled, issued, expires);
    }

    /// <summary>Only the names of <see cref="ModuleCode"/> are accepted, never numbers, and never <c>None</c>.</summary>
    private static ModuleCode ParseModule(JsonElement element)
    {
        var name = element.ValueKind == JsonValueKind.String ? element.GetString() : null;
        if (name is null || name == nameof(ModuleCode.None) || !Enum.GetNames<ModuleCode>().Contains(name, StringComparer.Ordinal))
        {
            throw Reject(LicenseLeaseRejectReason.Malformed);
        }

        return Enum.Parse<ModuleCode>(name, ignoreCase: false);
    }

    private static bool TryString(JsonElement root, string name, out string value)
    {
        value = string.Empty;
        if (root.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.String && element.GetString() is { } text)
        {
            value = text;
            return true;
        }

        return false;
    }

    private static bool TryTime(JsonElement root, string name, out DateTimeOffset value)
    {
        value = default;
        return TryString(root, name, out var text)
            && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out value);
    }

    private static byte[] Decode(string part)
    {
        try
        {
            return Base64Url.DecodeFromChars(part);
        }
        catch (FormatException)
        {
            throw Reject(LicenseLeaseRejectReason.Malformed);
        }
    }

    private static JsonDocument ParseJson(byte[] bytes)
    {
        try
        {
            return JsonDocument.Parse(bytes);
        }
        catch (JsonException)
        {
            throw Reject(LicenseLeaseRejectReason.Malformed);
        }
    }

    private static LicenseLeaseRejectedException Reject(LicenseLeaseRejectReason reason) => new(reason);
}
