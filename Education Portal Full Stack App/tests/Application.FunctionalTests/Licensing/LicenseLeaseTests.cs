using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Licensing.Commands.SetOfflineDeployment;
using EducationPortal.Application.Licensing.Commands.UploadLicenseLease;
using EducationPortal.Application.Licensing.Common;
using EducationPortal.Application.Licensing.Queries.GetLicenseStatus;
using EducationPortal.Application.Schools.Commands.UpdateSchoolDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Licensing;

/// <summary>
/// Offline licence leases and Read-Only Restricted Mode (EDP-21). Each use case is tested for a valid case, each rejected
/// lease reason, the restriction of writes, the recovery, and the denial cases (cloud school, another school's lease,
/// a user who is not an administrator, a school user who tries to switch the offline mode).
/// </summary>
public class LicenseLeaseTests : TestBase
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    [Test]
    public async Task ShouldAcceptAValidLeaseAndReportItActive()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Active", "lease-active.localhost");

        await UploadAsync(school, Lease(school, sequence: 1, issuedDays: -1, expiresDays: 30));

        var status = await StatusAsync(school);
        status.OfflineDeployment.ShouldBeTrue();
        status.Status.ShouldBe(LicenseStatus.Active);
        status.IsRestricted.ShouldBeFalse();
        status.Lease!.SequenceNumber.ShouldBe(1);
        status.Lease.EntitledModules.ShouldBe([ModuleCode.Students]);
    }

    [Test]
    public async Task ShouldReportAnExpiringLeaseAsExpiringSoon()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Soon", "lease-soon.localhost");

        await UploadAsync(school, Lease(school, sequence: 1, issuedDays: -360, expiresDays: 5));

        (await StatusAsync(school)).Status.ShouldBe(LicenseStatus.ExpiringSoon);
    }

    [Test]
    public async Task ShouldRefuseALeaseWhoseSignatureDoesNotVerify()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Tampered", "lease-tampered.localhost");
        var genuine = Lease(school, sequence: 1, issuedDays: -1, expiresDays: 30);
        var forged = Lease(school, sequence: 9, issuedDays: -1, expiresDays: 900);

        await RejectedAsync(school, LicenseTestKeys.WithPayloadOf(genuine, forged), LicenseLeaseRejectReason.BadSignature);
    }

    [Test]
    public async Task ShouldRefuseALeaseIssuedForAnotherSchool()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Wrong Tenant", "lease-wrong-tenant.localhost");
        var lease = LicenseTestKeys.Lease(Guid.NewGuid(), 1, Now.AddDays(-1), Now.AddDays(30));

        await RejectedAsync(school, lease, LicenseLeaseRejectReason.WrongTenant);
    }

    [Test]
    public async Task ShouldRefuseAReplayedSequenceNumber()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Replay", "lease-replay.localhost");
        await UploadAsync(school, Lease(school, sequence: 5, issuedDays: -1, expiresDays: 30));

        await RejectedAsync(school, Lease(school, sequence: 5, issuedDays: -1, expiresDays: 60), LicenseLeaseRejectReason.Replay);
        await RejectedAsync(school, Lease(school, sequence: 4, issuedDays: -1, expiresDays: 60), LicenseLeaseRejectReason.Replay);
    }

    [Test]
    public async Task ShouldRefuseAnAlgorithmOtherThanEs256()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Algorithm", "lease-algorithm.localhost");
        var lease = Lease(school, sequence: 1, issuedDays: -1, expiresDays: 30, algorithm: "HS256");

        await RejectedAsync(school, lease, LicenseLeaseRejectReason.AlgorithmNotAllowed);
    }

    [Test]
    public async Task ShouldRefuseAKeyThatIsNotPinned()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Key", "lease-key.localhost");
        var lease = Lease(school, sequence: 1, issuedDays: -1, expiresDays: 30, keyId: "rotated-away");

        await RejectedAsync(school, lease, LicenseLeaseRejectReason.UnknownKey);
    }

    [Test]
    public async Task ShouldRefuseAMalformedLease()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Malformed", "lease-malformed.localhost");

        await RejectedAsync(school, "not-a-lease", LicenseLeaseRejectReason.Malformed);
    }

    [Test]
    public async Task ShouldRestrictWritesWhenNoLeaseWasUploaded()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Missing", "lease-missing.localhost");

        (await StatusAsync(school)).Status.ShouldBe(LicenseStatus.Missing);
        await Should.ThrowAsync<LicenseRestrictedException>(() => RenameAsync(school, "Refused"));
    }

    [Test]
    public async Task ShouldRestrictWritesWhenTheLeaseHasExpiredAndLiftThemOnRenewal()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Expired", "lease-expired.localhost");
        await UploadAsync(school, Lease(school, sequence: 1, issuedDays: -60, expiresDays: -1));

        var expired = await StatusAsync(school);
        expired.Status.ShouldBe(LicenseStatus.Expired);
        expired.IsRestricted.ShouldBeTrue();
        await Should.ThrowAsync<LicenseRestrictedException>(() => RenameAsync(school, "Refused"));

        // Reads still work while restricted.
        (await StatusAsync(school)).IsRestricted.ShouldBeTrue();

        // Recovery: a newer signed lease lifts the restriction at once.
        await UploadAsync(school, Lease(school, sequence: 2, issuedDays: -1, expiresDays: 30));
        (await StatusAsync(school)).Status.ShouldBe(LicenseStatus.Active);
        await RenameAsync(school, "Renamed After Renewal");
    }

    [Test]
    public async Task ShouldRestrictWritesOnAClockRollbackAndRefuseAnUploadWhileTheClockIsBehind()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Rollback", "lease-rollback.localhost");
        await UploadAsync(school, Lease(school, sequence: 1, issuedDays: -1, expiresDays: 30));

        // The server last saw a time a day ahead, so the device clock has been moved back.
        await SetLastObservedAsync(school, Now.AddDays(1));

        (await StatusAsync(school)).Status.ShouldBe(LicenseStatus.ClockRollback);
        await Should.ThrowAsync<LicenseRestrictedException>(() => RenameAsync(school, "Refused"));
        await RejectedAsync(school, Lease(school, sequence: 2, issuedDays: -1, expiresDays: 30), LicenseLeaseRejectReason.ClockRollback);
    }

    [Test]
    public async Task ShouldNeverRestrictACloudSchool()
    {
        var school = await TestApp.AddSchoolAsync("Lease Cloud", "lease-cloud.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@lease-cloud.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        var status = await StatusAsync(school);
        status.Status.ShouldBe(LicenseStatus.NotRequired);
        status.IsRestricted.ShouldBeFalse();
        await RenameAsync(school, "Still Writable");
    }

    [Test]
    public async Task ShouldRefuseAnUploadFromSomeoneWhoIsNotTheAdministrator()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Role", "lease-role.localhost");
        await TestApp.RunAsUserAsync(school.Id, "clerk@lease-role.localhost", TestApp.DefaultUserPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new UploadLicenseLeaseCommand
        {
            Lease = Lease(school, sequence: 1, issuedDays: -1, expiresDays: 30),
        }));
    }

    [Test]
    public async Task ShouldLetOnlyTheMasterTenantSwitchOfflineDeployment()
    {
        var school = await TestApp.AddSchoolAsync("Lease Switch", "lease-switch.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@lease-switch.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SetOfflineDeploymentCommand
        {
            SchoolId = school.PublicId,
            Enabled = true,
        }));
    }

    [Test]
    public async Task ShouldAuditAnAcceptedAndARefusedUpload()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Audit", "lease-audit.localhost");
        var actor = TestApp.GetUserId()!;

        await RejectedAsync(school, "not-a-lease", LicenseLeaseRejectReason.Malformed);
        await UploadAsync(school, Lease(school, sequence: 1, issuedDays: -1, expiresDays: 30));

        var events = await TestApp.FindAuditEventsAsync(actor);
        events.ShouldContain(e => e.EventType == SecurityAuditEventType.LicenseLeaseRejected && e.Outcome == SecurityAuditOutcome.Failure);
        events.ShouldContain(e => e.EventType == SecurityAuditEventType.LicenseLeaseUploaded && e.Outcome == SecurityAuditOutcome.Success);
    }

    [Test]
    public async Task ShouldRefuseAnUnauthenticatedUpload()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Signed Out", "lease-signed-out.localhost");
        TestApp.UseTenant(school.Id);
        TestApp.SignOut();

        await Should.ThrowAsync<UnauthorizedAccessException>(() => TestApp.SendAsync(new UploadLicenseLeaseCommand
        {
            Lease = Lease(school, sequence: 1, issuedDays: -1, expiresDays: 30),
        }));
    }

    [Test]
    public async Task ShouldRefuseTheLicenceStatusWhenTheSchoolModuleIsOff()
    {
        var school = await SetUpOfflineSchoolAsync("Lease Module Off", "lease-module-off.localhost");
        await SwitchSchoolModuleAsync(ModuleCode.School, active: false);
        try
        {
            TestApp.UseTenant(school.Id);
            await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<LicenseStatusDto>(new GetLicenseStatusQuery()));
        }
        finally
        {
            await SwitchSchoolModuleAsync(ModuleCode.School, active: true);
        }
    }

    private static async Task SwitchSchoolModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }

    /// <summary>A school with offline deployment switched on by the master tenant, and its administrator signed in.</summary>
    private static async Task<EntityIds> SetUpOfflineSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsAdministratorAsync();
        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(new SetOfflineDeploymentCommand { SchoolId = school.PublicId, Enabled = true });
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static string Lease(EntityIds school, long sequence, int issuedDays, int expiresDays, string? algorithm = null, string? keyId = null) =>
        LicenseTestKeys.Lease(
            school.PublicId,
            sequence,
            Now.AddDays(issuedDays),
            Now.AddDays(expiresDays),
            algorithm: algorithm ?? "ES256",
            keyId: keyId ?? LicenseTestKeys.KeyId);

    private static async Task UploadAsync(EntityIds school, string lease)
    {
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new UploadLicenseLeaseCommand { Lease = lease });
    }

    private static async Task RejectedAsync(EntityIds school, string lease, LicenseLeaseRejectReason reason)
    {
        TestApp.UseTenant(school.Id);
        var rejected = await Should.ThrowAsync<LicenseLeaseRejectedException>(() => TestApp.SendAsync(new UploadLicenseLeaseCommand { Lease = lease }));
        rejected.Reason.ShouldBe(reason);
    }

    private static async Task<LicenseStatusDto> StatusAsync(EntityIds school)
    {
        TestApp.UseTenant(school.Id);
        return await TestApp.SendAsync<LicenseStatusDto>(new GetLicenseStatusQuery());
    }

    private static async Task RenameAsync(EntityIds school, string localName)
    {
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new UpdateSchoolDetailsCommand { LocalName = localName });
    }

    private static async Task SetLastObservedAsync(EntityIds school, DateTimeOffset observed)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var state = await context.LicenseStates.SingleAsync(s => s.SchoolId == school.Id);
        state.Observe(observed);
        await context.SaveChangesAsync();
    }
}
