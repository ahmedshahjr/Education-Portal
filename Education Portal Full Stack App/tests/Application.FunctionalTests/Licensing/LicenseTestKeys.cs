using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EducationPortal.Application.FunctionalTests.Licensing;

/// <summary>
/// A test-only ES256 key that signs licence leases, and the matching public key the test host pins (EDP-21). The private
/// key never leaves the test process; in production it stays with the cloud control plane.
/// </summary>
internal static class LicenseTestKeys
{
    public const string KeyId = "functional-test-2026";

    private static readonly ECDsa SigningKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    public static string PublicKeyPem => SigningKey.ExportSubjectPublicKeyInfoPem();

    /// <summary>A compact ES256 lease for <paramref name="tenantPublicId"/>, signed with the test key.</summary>
    public static string Lease(
        Guid tenantPublicId,
        long sequence,
        DateTimeOffset issued,
        DateTimeOffset expires,
        string[]? modules = null,
        string keyId = KeyId,
        string algorithm = "ES256")
    {
        var header = Encode(new Dictionary<string, object> { ["alg"] = algorithm, ["kid"] = keyId });
        var payload = Encode(new Dictionary<string, object>
        {
            ["tenant_public_id"] = tenantPublicId.ToString(),
            ["country_pack_code"] = "PK",
            ["entitled_modules"] = modules ?? ["Students"],
            ["sequence_number"] = sequence,
            ["issued_utc"] = issued.ToString("O"),
            ["expires_utc"] = expires.ToString("O"),
        });

        var signature = SigningKey.SignData(
            Encoding.ASCII.GetBytes(header + "." + payload),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

        return header + "." + payload + "." + Base64Url(signature);
    }

    /// <summary>The same lease with its payload swapped for <paramref name="otherPayloadLease"/>'s, so the signature no longer matches.</summary>
    public static string WithPayloadOf(string lease, string otherPayloadLease)
    {
        var parts = lease.Split('.');
        var otherParts = otherPayloadLease.Split('.');
        return parts[0] + "." + otherParts[1] + "." + parts[2];
    }

    private static string Encode(Dictionary<string, object> claims) =>
        Base64Url(JsonSerializer.SerializeToUtf8Bytes(claims));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
