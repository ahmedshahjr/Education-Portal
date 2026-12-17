using System.Security.Cryptography;
using EducationPortal.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;

namespace EducationPortal.Infrastructure.Licensing;

/// <summary>
/// The pinned public keys that verify licence leases (EDP-21), read from <c>Licensing:VerificationKeys</c>: a list of
/// <c>KeyId</c> and <c>PublicKeyPem</c> (SubjectPublicKeyInfo, P-256). Public keys are not secrets, so they live in
/// configuration. With no key pinned every lease is refused, which fails closed.
/// </summary>
public sealed class LicenseVerificationKeys(IConfiguration configuration) : ILicenseVerificationKeys
{
    private const string Section = "Licensing:VerificationKeys";

    public ECDsa? Find(string keyId)
    {
        var entry = configuration.GetSection(Section).GetChildren()
            .FirstOrDefault(e => string.Equals(e["KeyId"], keyId, StringComparison.Ordinal));

        if (entry?["PublicKeyPem"] is not { Length: > 0 } pem)
        {
            return null;
        }

        var key = ECDsa.Create();
        key.ImportFromPem(pem);
        return key.KeySize == 256 ? key : null;
    }
}
