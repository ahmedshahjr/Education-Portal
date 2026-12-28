using System.Security.Cryptography;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Secrets;
using EducationPortal.Infrastructure.Secrets;

namespace EducationPortal.Application.FunctionalTests.Security;

/// <summary>
/// An in-memory platform secret store for the tests. It holds one fixed AES-256 key (generated per test run), so no
/// test needs Vault or a cloud store, and nothing is written to disk.
/// </summary>
internal sealed class FakeSecretStore : ISecretProvider
{
    public static readonly string FieldKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    /// <summary>False while a test checks what happens when the host has no secret store. The test sets it back.</summary>
    public static bool IsConfigured { get; set; } = true;

    public Task<string?> GetSecretAsync(SecretKey key, CancellationToken cancellationToken) =>
        !IsConfigured ? new NotConfiguredSecretProvider().GetSecretAsync(key, cancellationToken)
        : Task.FromResult(key.Path == SecretKey.Platform("field-encryption-key").Path ? FieldKey : null);

    public Task SetSecretAsync(SecretKey key, string value, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The test store is read only.");

    public Task DeleteSecretAsync(SecretKey key, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The test store is read only.");
}

/// <summary>
/// Gives each school its own blind-index salt, derived from the school id, so a test can check that two schools never
/// share an index. The school comes from <see cref="ICurrentTenant"/>, as in production.
/// </summary>
internal sealed class FakeTenantSecretStore(ICurrentTenant currentTenant) : ITenantSecretProvider
{
    public Task<string?> GetAsync(string name, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(name == "blind-index-salt" ? $"salt-for-school-{currentTenant.SchoolId}" : null);

    public Task SetAsync(string name, string value, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The test store is read only.");

    public Task DeleteAsync(string name, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The test store is read only.");
}
