using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Commands.BulkSetPeriodCutoff;
using EducationPortal.Application.DataLocks.Commands.GrantPeriodUnlock;
using EducationPortal.Application.DataLocks.Commands.RelockPeriod;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.DataLocks.Queries.GetPeriodLockHistory;
using EducationPortal.Application.DataLocks.Queries.GetPeriodLocks;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.DataLocks;

/// <summary>
/// Period data locks (EDP-6): a cutoff stops writes dated on or before it, a temporary unlock opens a section for a short
/// time with a reason, and every change is in the history. Each use case is tested for a valid case, a rejected case and
/// the denial cases (module off, another school's campus, no assignment to the campus).
/// </summary>
public class PeriodLockTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Test]
    public async Task ShouldSetACutoffAndListItOnTheCampus()
    {
        var school = await SetUpSchoolAsync("Locks One", "locks-one.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = campus,
            Section = DataLockSection.FeesCollection,
            CutoffDate = Today.AddDays(-30),
        });

        var locks = await TestApp.SendAsync<IReadOnlyList<PeriodLockDto>>(new GetPeriodLocksQuery { CampusId = campus });
        locks.Count.ShouldBe(Enum.GetValues<DataLockSection>().Length);
        var fees = locks.Single(l => l.Section == DataLockSection.FeesCollection);
        fees.CutoffDate.ShouldBe(Today.AddDays(-30));
        fees.IsUnlocked.ShouldBeFalse();
        locks.Single(l => l.Section == DataLockSection.HrPayrollRuns).CutoffDate.ShouldBeNull();
    }

    [Test]
    public async Task ShouldShowWhoChangedASectionLastAndWhen()
    {
        var school = await SetUpSchoolAsync("Locks Last Change", "locks-last-change.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        var before = await TestApp.SendAsync<IReadOnlyList<PeriodLockDto>>(new GetPeriodLocksQuery { CampusId = campus });
        before.Single(l => l.Section == DataLockSection.FeesCollection).LastUpdatedAt.ShouldBeNull();

        await TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = campus,
            Section = DataLockSection.FeesCollection,
            CutoffDate = Today.AddDays(-30),
        });

        var locks = await TestApp.SendAsync<IReadOnlyList<PeriodLockDto>>(new GetPeriodLocksQuery { CampusId = campus });
        var history = await TestApp.SendAsync<IReadOnlyList<PeriodLockChangeDto>>(new GetPeriodLockHistoryQuery
        {
            CampusId = campus,
            Section = DataLockSection.FeesCollection,
        });
        var newest = history.OrderByDescending(h => h.At).First();
        var fees = locks.Single(l => l.Section == DataLockSection.FeesCollection);
        fees.LastUpdatedBy.ShouldBe(newest.ActorId);
        fees.LastUpdatedAt.ShouldBe(newest.At);
        locks.Single(l => l.Section == DataLockSection.HrPayrollRuns).LastUpdatedAt.ShouldBeNull();
    }

    [Test]
    public async Task ShouldLockEverySectionOfAGroupToOneDateAndNoOther()
    {
        var school = await SetUpSchoolAsync("Locks Group", "locks-group.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        var changed = await TestApp.SendAsync<int>(new BulkSetPeriodCutoffCommand
        {
            CampusId = campus,
            Group = DataLockGroup.Fees,
            CutoffDate = Today.AddDays(-30),
        });

        changed.ShouldBe(3);
        var locks = await TestApp.SendAsync<IReadOnlyList<PeriodLockDto>>(new GetPeriodLocksQuery { CampusId = campus });
        foreach (var section in DataLockGroups.SectionsOf(DataLockGroup.Fees))
        {
            locks.Single(l => l.Section == section).CutoffDate.ShouldBe(Today.AddDays(-30));
        }

        locks.Single(l => l.Section == DataLockSection.AccountingVouchers).CutoffDate.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseTheWholeGroupWhenOneSectionMovesBackwardWithoutAReason()
    {
        var school = await SetUpSchoolAsync("Locks Group Reason", "locks-group-reason.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.FeesBilling, CutoffDate = Today.AddDays(-10) });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<int>(new BulkSetPeriodCutoffCommand
        {
            CampusId = campus,
            Group = DataLockGroup.Fees,
            CutoffDate = Today.AddDays(-30),
        }));

        var locks = await TestApp.SendAsync<IReadOnlyList<PeriodLockDto>>(new GetPeriodLocksQuery { CampusId = campus });
        locks.Single(l => l.Section == DataLockSection.FeesBilling).CutoffDate.ShouldBe(Today.AddDays(-10));
        locks.Single(l => l.Section == DataLockSection.FeesCollection).CutoffDate.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAGroupCutoffInTheFuture()
    {
        var school = await SetUpSchoolAsync("Locks Group Future", "locks-group-future.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<int>(new BulkSetPeriodCutoffCommand
        {
            CampusId = campus,
            Group = DataLockGroup.Fees,
            CutoffDate = Today.AddDays(1),
        }));
    }

    [Test]
    public void EveryLockSectionBelongsToExactlyOneGroup()
    {
        var grouped = Enum.GetValues<DataLockGroup>().SelectMany(DataLockGroups.SectionsOf).ToList();
        grouped.Count.ShouldBe(Enum.GetValues<DataLockSection>().Length);
        grouped.Distinct().Count().ShouldBe(grouped.Count);
    }

    [Test]
    public async Task ShouldRefuseACutoffInTheFuture()
    {
        var school = await SetUpSchoolAsync("Locks Future", "locks-future.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = campus,
            Section = DataLockSection.FeesCollection,
            CutoffDate = Today.AddDays(1),
        }));
    }

    [Test]
    public async Task ShouldRefuseACutoffAfterTodayInTheCampusCountryTimeZone()
    {
        // Karachi is ahead of UTC, so its today is never before UTC today: a cutoff one day after Karachi's today is always refused.
        var country = await TestApp.AddCountryAsync("PK", "Pakistan", ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("Locks Karachi", "locks-karachi.localhost", country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.DataLocks]);
        await TestApp.RunAsUserAsync(school.Id, "admin@locks-karachi.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var karachiToday = DataLockRules.TodayIn(TimeProvider.System, "Asia/Karachi");

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = campus,
            Section = DataLockSection.FeesCollection,
            CutoffDate = karachiToday.AddDays(1),
        }));
    }

    [Test]
    public async Task ShouldRequireAReasonWhenTheCutoffMovesBackward()
    {
        var school = await SetUpSchoolAsync("Locks Backward", "locks-backward.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.ExamsMarkSheets, CutoffDate = Today.AddDays(-10) });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = campus,
            Section = DataLockSection.ExamsMarkSheets,
            CutoffDate = Today.AddDays(-20),
        }));

        await TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = campus,
            Section = DataLockSection.ExamsMarkSheets,
            CutoffDate = Today.AddDays(-20),
            Reason = "Parent's appeal on a closed term",
        });

        var history = await TestApp.SendAsync<IReadOnlyList<PeriodLockChangeDto>>(new GetPeriodLockHistoryQuery
        {
            CampusId = campus,
            Section = DataLockSection.ExamsMarkSheets,
        });
        history.Count.ShouldBe(2);
        history[0].NewCutoff.ShouldBe(Today.AddDays(-20));
        history[0].Reason.ShouldBe("Parent's appeal on a closed term");
    }

    [Test]
    public async Task ShouldBlockAWriteOnOrBeforeTheCutoffAndAllowOneAfterIt()
    {
        var school = await SetUpSchoolAsync("Locks Guard", "locks-guard.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.FeesCollection, CutoffDate = Today.AddDays(-30) });

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var onCutoff = await Should.ThrowAsync<DataLockViolationException>(() => GuardAsync(school.Id, campusId, DataLockSection.FeesCollection, Today.AddDays(-30)));
        onCutoff.CutoffDate.ShouldBe(Today.AddDays(-30));
        await Should.ThrowAsync<DataLockViolationException>(() => GuardAsync(school.Id, campusId, DataLockSection.FeesCollection, Today.AddDays(-31)));
        await GuardAsync(school.Id, campusId, DataLockSection.FeesCollection, Today.AddDays(-29));
        await GuardAsync(school.Id, campusId, DataLockSection.ExamsMarkSheets, Today.AddDays(-31)); // another section is open
    }

    [Test]
    public async Task ShouldOpenALockedSectionForAShortUnlockWithAReasonAndRelockIt()
    {
        var school = await SetUpSchoolAsync("Locks Unlock", "locks-unlock.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.FeesBilling, CutoffDate = Today.AddDays(-5) });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new GrantPeriodUnlockCommand
        {
            CampusId = campus,
            Section = DataLockSection.FeesBilling,
            Reason = " ",
        }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new GrantPeriodUnlockCommand
        {
            CampusId = campus,
            Section = DataLockSection.FeesBilling,
            Reason = "Correction",
            DurationHours = 73,
        }));

        var expiresAt = await TestApp.SendAsync<DateTimeOffset>(new GrantPeriodUnlockCommand
        {
            CampusId = campus,
            Section = DataLockSection.FeesBilling,
            Reason = "Wrong invoice amount",
        });
        (expiresAt - DateTimeOffset.UtcNow).TotalHours.ShouldBeInRange(23, 24.1);

        await GuardAsync(school.Id, campusId, DataLockSection.FeesBilling, Today.AddDays(-5)); // open while unlocked

        var locks = await TestApp.SendAsync<IReadOnlyList<PeriodLockDto>>(new GetPeriodLocksQuery { CampusId = campus });
        var billing = locks.Single(l => l.Section == DataLockSection.FeesBilling);
        billing.IsUnlocked.ShouldBeTrue();
        billing.UnlockReason.ShouldBe("Wrong invoice amount");

        (await TestApp.SendAsync<bool>(new RelockPeriodCommand { CampusId = campus, Section = DataLockSection.FeesBilling })).ShouldBeTrue();
        await Should.ThrowAsync<DataLockViolationException>(() => GuardAsync(school.Id, campusId, DataLockSection.FeesBilling, Today.AddDays(-5)));
        (await TestApp.SendAsync<bool>(new RelockPeriodCommand { CampusId = campus, Section = DataLockSection.FeesBilling })).ShouldBeFalse();
    }

    [Test]
    public async Task ShouldWriteASecurityAuditEventForAnUnlockAndForTheRelock()
    {
        var school = await SetUpSchoolAsync("Locks Audit", "locks-audit.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.FeesBilling, CutoffDate = Today.AddDays(-5) });

        await TestApp.SendAsync(new GrantPeriodUnlockCommand
        {
            CampusId = campus,
            Section = DataLockSection.FeesBilling,
            Reason = "Wrong invoice amount",
        });
        await TestApp.SendAsync<bool>(new RelockPeriodCommand { CampusId = campus, Section = DataLockSection.FeesBilling });

        var events = await PeriodLockAuditEventsAsync(school.Id);
        events.Count(e => e.EventType == SecurityAuditEventType.PeriodLockChanged).ShouldBeGreaterThanOrEqualTo(2);
    }

    private static async Task<List<SecurityAuditEvent>> PeriodLockAuditEventsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents.AsNoTracking()
            .Where(e => e.ActorSchoolId == schoolId && e.EventType == SecurityAuditEventType.PeriodLockChanged)
            .ToListAsync();
    }

    [Test]
    public async Task ShouldRefuseALockOfAnotherSchoolsCampusGroup()
    {
        var two = await SetUpSchoolAsync("Locks Group Iso Two", "locks-group-iso-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        var one = await SetUpSchoolAsync("Locks Group Iso One", "locks-group-iso-one.localhost");

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<int>(new BulkSetPeriodCutoffCommand
        {
            CampusId = campusOfTwo,
            Group = DataLockGroup.Fees,
            CutoffDate = Today.AddDays(-30),
        }));
    }

    [Test]
    public async Task ShouldRefuseALockOfAGroupWhenTheModuleIsOff()
    {
        var school = await SetUpSchoolAsync("Locks Group Module Off", "locks-group-module-off.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await SwitchModuleAsync(ModuleCode.DataLocks, active: false);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<int>(new BulkSetPeriodCutoffCommand
        {
            CampusId = campus,
            Group = DataLockGroup.Fees,
            CutoffDate = Today.AddDays(-30),
        }));
    }

    [Test]
    public async Task ShouldRefuseTheLocksWhenTheMasterHasSwitchedTheModuleOff()
    {
        var school = await SetUpSchoolAsync("Locks Module Off", "locks-module-off.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await SwitchModuleAsync(ModuleCode.DataLocks, active: false);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<PeriodLockDto>>(new GetPeriodLocksQuery { CampusId = campus }));
    }

    [Test]
    public async Task ShouldRefuseTheLocksWithoutASignIn()
    {
        var school = await SetUpSchoolAsync("Locks Anonymous", "locks-anonymous.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        TestApp.SignOut();

        await Should.ThrowAsync<UnauthorizedAccessException>(() => TestApp.SendAsync<IReadOnlyList<PeriodLockDto>>(new GetPeriodLocksQuery { CampusId = campus }));
    }

    private static async Task SwitchModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsCampus()
    {
        var two = await SetUpSchoolAsync("Locks Isolation Two", "locks-iso-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        var one = await SetUpSchoolAsync("Locks Isolation One", "locks-iso-one.localhost");

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<PeriodLockDto>>(new GetPeriodLocksQuery { CampusId = campusOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Locks Unassigned", "locks-unassigned.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "clerk@locks-unassigned.local", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<PeriodLockDto>>(new GetPeriodLocksQuery { CampusId = campus }));
    }

    /// <summary>A school with the Period data locks module and an administrator who may act on every campus.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.DataLocks]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    /// <summary>Runs the guard that every date-sensitive write calls, for the school's tenant.</summary>
    private static async Task GuardAsync(int schoolId, int campusId, DataLockSection section, DateOnly effectiveDate)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        await DataLockRules.EnsureOpenAsync(context, TimeProvider.System, campusId, section, effectiveDate, CancellationToken.None);
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
