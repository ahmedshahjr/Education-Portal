using System.Security.Cryptography;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPortal.Application.FunctionalTests.Security;

/// <summary>
/// Column encryption and blind indexes (ADR-026, SEC-CRYPTO rules). Values are AES-256-GCM encrypted with a key from the
/// secret store, a changed value fails to decrypt, every unmasking read is audited with the record id but never the
/// value, and a school's blind index never matches another school's.
/// </summary>
public class FieldEncryptionTests : TestBase
{
    private const string RecordType = "Household";
    private const string RecordId = "11111111-2222-3333-4444-555555555555";
    private const string Secret = "guardian-national-id-123";

    /// <summary>A scope whose request host is the given school, as in production (ICurrentTenant).</summary>
    private static IServiceScope SchoolScope(int schoolId) =>
        TenantScope(TestApp.Resolve(TestApp.MasterSchoolId, isMaster: false) with { SchoolId = schoolId });

    private static IServiceScope TenantScope(ResolvedTenant tenant)
    {
        var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, tenant);
        return scope;
    }

    [Test]
    public async Task ShouldDecryptTheOriginalValueAfterEncrypting()
    {
        using var scope = SchoolScope(TestApp.MasterSchoolId);
        var encryptor = scope.ServiceProvider.GetRequiredService<IFieldEncryptor>();

        var stored = await encryptor.EncryptAsync(Secret, CancellationToken.None);
        var clear = await encryptor.DecryptAsync(stored, RecordType, RecordId, CancellationToken.None);

        stored.ShouldNotContain(Secret);
        clear.ShouldBe(Secret);
    }

    [Test]
    public async Task ShouldUseADifferentNonceForEveryEncryption()
    {
        using var scope = SchoolScope(TestApp.MasterSchoolId);
        var encryptor = scope.ServiceProvider.GetRequiredService<IFieldEncryptor>();

        var first = await encryptor.EncryptAsync(Secret, CancellationToken.None);
        var second = await encryptor.EncryptAsync(Secret, CancellationToken.None);

        first.ShouldNotBe(second);
    }

    [Test]
    public async Task ShouldRefuseAChangedValue()
    {
        using var scope = SchoolScope(TestApp.MasterSchoolId);
        var encryptor = scope.ServiceProvider.GetRequiredService<IFieldEncryptor>();
        var stored = await encryptor.EncryptAsync(Secret, CancellationToken.None);

        // Change one character in the middle, so the value stays valid base64 but no longer matches its tag.
        var middle = stored.Length / 2;
        var tampered = stored[..middle] + (stored[middle] == 'A' ? 'B' : 'A') + stored[(middle + 1)..];

        await Should.ThrowAsync<CryptographicException>(() =>
            encryptor.DecryptAsync(tampered, RecordType, RecordId, CancellationToken.None));
    }

    [Test]
    public async Task ShouldAuditEveryUnmaskingReadWithTheSchoolRecordButNotTheValue()
    {
        using var scope = SchoolScope(TestApp.MasterSchoolId);
        var encryptor = scope.ServiceProvider.GetRequiredService<IFieldEncryptor>();
        var stored = await encryptor.EncryptAsync(Secret, CancellationToken.None);

        await encryptor.DecryptAsync(stored, RecordType, RecordId, CancellationToken.None);

        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var entry = await context.SecurityAuditEvents
            .Where(e => e.EventType == SecurityAuditEventType.FieldUnmasked && e.TargetId == RecordId)
            .SingleAsync();

        entry.ShouldSatisfyAllConditions(
            e => e.TargetType.ShouldBe(RecordType),
            e => e.Outcome.ShouldBe(SecurityAuditOutcome.Success),
            e => e.TargetId.ShouldBe(RecordId),
            e => e.ActorSchoolId.ShouldBe(TestApp.MasterSchoolId));
        entry.TargetId.ShouldNotBe(Secret);
    }

    [Test]
    public async Task ShouldHashTheSameValueToTheSameIndexWithinOneSchool()
    {
        using var scope = SchoolScope(TestApp.MasterSchoolId);
        var hasher = scope.ServiceProvider.GetRequiredService<IBlindIndexHasher>();

        var first = await hasher.HashAsync(Secret, CancellationToken.None);
        var second = await hasher.HashAsync(Secret, CancellationToken.None);

        first.Length.ShouldBe(64);
        first.ShouldMatch("^[0-9a-f]{64}$");
        second.ShouldBe(first);
    }

    [Test]
    public async Task ShouldNotShareAnIndexBetweenSchools()
    {
        var schoolA = TestApp.MasterSchoolId;
        var schoolB = TestApp.MasterSchoolId + 1;  // Only the id matters: the salt is derived from it.

        string indexA;
        using (var scopeA = SchoolScope(schoolA))
        {
            indexA = await scopeA.ServiceProvider.GetRequiredService<IBlindIndexHasher>()
                .HashAsync(Secret, CancellationToken.None);
        }

        using var scopeB = SchoolScope(schoolB);
        var indexB = await scopeB.ServiceProvider.GetRequiredService<IBlindIndexHasher>()
            .HashAsync(Secret, CancellationToken.None);

        indexB.ShouldNotBe(indexA);
    }
}
