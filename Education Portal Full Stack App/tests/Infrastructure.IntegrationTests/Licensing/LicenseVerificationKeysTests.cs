using System.Security.Cryptography;
using EducationPortal.Infrastructure.Licensing;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Licensing;

/// <summary>
/// The pinned public keys that verify licence leases (EDP-21), read from configuration. Only a pinned P-256 key is returned;
/// an unknown id, a key of another curve and a missing setting all fail closed with no key.
/// </summary>
public class LicenseVerificationKeysTests
{
    [Test]
    public void ShouldReturnThePinnedP256KeyByItsId()
    {
        using var pinned = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var keys = Keys(("2026-a", pinned.ExportSubjectPublicKeyInfoPem()));

        using var found = keys.Find("2026-a");

        found.ShouldNotBeNull();
        found.KeySize.ShouldBe(256);
        found.ExportSubjectPublicKeyInfo().ShouldBe(pinned.ExportSubjectPublicKeyInfo());
    }

    [Test]
    public void ShouldReturnNoKeyForAnIdThatIsNotPinned()
    {
        using var pinned = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var keys = Keys(("2026-a", pinned.ExportSubjectPublicKeyInfoPem()));

        keys.Find("2026-b").ShouldBeNull();
    }

    [Test]
    public void ShouldRefuseAKeyThatIsNotP256()
    {
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var keys = Keys(("2026-a", other.ExportSubjectPublicKeyInfoPem()));

        keys.Find("2026-a").ShouldBeNull();
    }

    [Test]
    public void ShouldReturnNoKeyWhenNothingIsConfigured()
    {
        Keys().Find("2026-a").ShouldBeNull();
    }

    private static LicenseVerificationKeys Keys(params (string KeyId, string Pem)[] entries)
    {
        var values = new Dictionary<string, string?>();
        for (var i = 0; i < entries.Length; i++)
        {
            values[$"Licensing:VerificationKeys:{i}:KeyId"] = entries[i].KeyId;
            values[$"Licensing:VerificationKeys:{i}:PublicKeyPem"] = entries[i].Pem;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return new LicenseVerificationKeys(configuration);
    }
}
