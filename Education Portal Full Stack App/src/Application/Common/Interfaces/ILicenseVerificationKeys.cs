using System.Security.Cryptography;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// The pinned public keys that verify licence leases (EDP-21). The private signing key stays with the cloud control plane;
/// the campus server holds only public keys, selected by key id so keys can rotate.
/// </summary>
public interface ILicenseVerificationKeys
{
    /// <summary>The public key with this id, or <c>null</c> when no such key is pinned (the lease is then refused).</summary>
    ECDsa? Find(string keyId);
}
