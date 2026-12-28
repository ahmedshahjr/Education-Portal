using System.Security.Cryptography;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Secrets;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Secrets;
using EducationPortal.Infrastructure.Security;
using EducationPortal.Infrastructure.IntegrationTests.Secrets;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Security;

/// <summary>
/// Wiring of the field encryption and blind index to their secret stores (ADR-006, ADR-026, SEC-CRYPTO rules): the key
/// and the salt are read only from the store under their logical keys, a missing key or salt fails closed, and every
/// unmasking read goes through the security audit log.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class FieldEncryptionIntegrationTests
{
    private readonly InMemorySecretProvider _store = new();
    private readonly RecordingAuditLog _audit = new();

    [SetUp]
    public void SetUp()
    {
        _store.Values["platform/field-encryption-key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    }

    [Test]
    public async Task ShouldReadTheKeyFromTheSecretStoreUnderItsLogicalKey()
    {
        await new AeadFieldEncryptor(_store, _audit).EncryptAsync("value", CancellationToken.None);

        _store.Gets.ShouldBeGreaterThan(0);
        _store.Values.Keys.ShouldContain("platform/field-encryption-key");
    }

    [Test]
    public async Task ShouldNotDecryptWithADifferentKey()
    {
        var stored = await new AeadFieldEncryptor(_store, _audit).EncryptAsync("value", CancellationToken.None);

        var otherStore = new InMemorySecretProvider();
        otherStore.Values["platform/field-encryption-key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var other = new AeadFieldEncryptor(otherStore, _audit);

        await Should.ThrowAsync<CryptographicException>(() =>
            other.DecryptAsync(stored, "Household", "record-1", CancellationToken.None));
    }

    [Test]
    public async Task ShouldFailClosedWhenTheKeyIsMissing()
    {
        _store.Values.Clear();
        var encryptor = new AeadFieldEncryptor(_store, _audit);

        await Should.ThrowAsync<ServiceUnavailableException>(() => encryptor.EncryptAsync("value", CancellationToken.None));
        _audit.Records.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAKeyThatIsNotAes256()
    {
        _store.Values["platform/field-encryption-key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));

        await Should.ThrowAsync<ServiceUnavailableException>(() =>
            new AeadFieldEncryptor(_store, _audit).EncryptAsync("value", CancellationToken.None));
    }

    [Test]
    public async Task ShouldNotReturnAValueWhenTheAuditRecordCannotBeWritten()
    {
        var stored = await new AeadFieldEncryptor(_store, _audit).EncryptAsync("value", CancellationToken.None);
        var failing = new AeadFieldEncryptor(_store, new FailingAuditLog());

        await Should.ThrowAsync<InvalidOperationException>(() =>
            failing.DecryptAsync(stored, "Household", "record-1", CancellationToken.None));
    }

    [Test]
    public async Task ShouldAuditEveryDecryptWithTheRecordButNotTheValue()
    {
        var encryptor = new AeadFieldEncryptor(_store, _audit);
        var stored = await encryptor.EncryptAsync("secret-value", CancellationToken.None);

        var clear = await encryptor.DecryptAsync(stored, "Household", "record-1", CancellationToken.None);

        clear.ShouldBe("secret-value");
        var record = _audit.Records.ShouldHaveSingleItem();
        record.ShouldSatisfyAllConditions(
            r => r.EventType.ShouldBe(SecurityAuditEventType.FieldUnmasked),
            r => r.TargetType.ShouldBe("Household"),
            r => r.TargetId.ShouldBe("record-1"));
        _audit.Records.ShouldAllBe(r => r.TargetId != "secret-value" && r.TargetType != "secret-value");
    }

    [Test]
    public async Task ShouldSaltTheBlindIndexWithTheSchoolsOwnSecret()
    {
        var tenantStore = new InMemorySecretProvider();
        tenantStore.Values["tenants/2/blind-index-salt"] = "salt-2";
        tenantStore.Values["tenants/3/blind-index-salt"] = "salt-3";

        var hashFor2 = await new BlindIndexHasher(new TenantSecretProvider(new FakeCurrentTenant(2), tenantStore))
            .HashAsync("A-123", CancellationToken.None);
        var hashFor3 = await new BlindIndexHasher(new TenantSecretProvider(new FakeCurrentTenant(3), tenantStore))
            .HashAsync("A-123", CancellationToken.None);
        var again = await new BlindIndexHasher(new TenantSecretProvider(new FakeCurrentTenant(2), tenantStore))
            .HashAsync("A-123", CancellationToken.None);

        hashFor2.ShouldBe(again);
        hashFor2.ShouldNotBe(hashFor3);
    }

    [Test]
    public async Task ShouldFailClosedWhenTheSchoolHasNoSalt()
    {
        var hasher = new BlindIndexHasher(new TenantSecretProvider(new FakeCurrentTenant(9), new InMemorySecretProvider()));

        await Should.ThrowAsync<InvalidOperationException>(() => hasher.HashAsync("A-123", CancellationToken.None));
    }

    /// <summary>Keeps the records it is given, so a test can read them.</summary>
    private sealed class RecordingAuditLog : ISecurityAuditLog
    {
        public List<(SecurityAuditEventType EventType, string? TargetType, string? TargetId)> Records { get; } = [];

        public Task WriteAsync(
            SecurityAuditEventType eventType,
            SecurityAuditOutcome outcome,
            string? actorUserId = null,
            string? targetType = null,
            string? targetId = null,
            string? details = null)
        {
            Records.Add((eventType, targetType, targetId));
            return Task.CompletedTask;
        }
    }

    private sealed class FailingAuditLog : ISecurityAuditLog
    {
        public Task WriteAsync(
            SecurityAuditEventType eventType,
            SecurityAuditOutcome outcome,
            string? actorUserId = null,
            string? targetType = null,
            string? targetId = null,
            string? details = null) =>
            throw new InvalidOperationException("The audit log is unavailable.");
    }
}
