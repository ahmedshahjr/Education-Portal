using System.Security.Cryptography;
using System.Text;
using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Infrastructure.Security;

/// <summary>
/// HMAC-SHA256 blind index keyed with the current school's salt (ADR-026). The salt comes from
/// <see cref="ITenantSecretProvider"/>, which takes the school from the host, so a school never shares an index
/// with another school. A missing salt fails closed.
/// </summary>
internal sealed class BlindIndexHasher(ITenantSecretProvider tenantSecrets) : IBlindIndexHasher
{
    public const string SaltSecretName = "blind-index-salt";

    public async Task<string> HashAsync(string value, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(value);

        var salt = await tenantSecrets.GetAsync(SaltSecretName, cancellationToken)
            ?? throw new InvalidOperationException("The blind index salt is not configured for this school.");

        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(salt), Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(mac).ToLowerInvariant();
    }
}
