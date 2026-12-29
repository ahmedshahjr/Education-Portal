using System.Runtime.CompilerServices;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Data.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Modules;

/// <summary>
/// The backfill that adds Clubs to a deployed Full plan and to the schools on it (EDP-62). It changes nothing when it runs
/// again, and schools on no plan or another plan get nothing.
/// </summary>
public class ClubsInFullPlanBackfillTests : TestBase
{
    [Test]
    public async Task ShouldAddClubsToTheFullPlanAndItsSchoolsOnceWithAnAuditEntry()
    {
        var onFull = await TestApp.AddSchoolAsync("Clubs Full", "clubs-full.localhost");
        var noPlan = await TestApp.AddSchoolAsync("Clubs None", "clubs-none.localhost");
        await TestApp.SubscribeAsync(onFull.Id, []);
        await TestApp.SubscribeAsync(noPlan.Id, []);
        var planId = await PutOnNewFullPlanAsync(onFull.Id);

        await RunBackfillAsync();
        await RunBackfillAsync();

        (await CountAsync(db => db.PlanModules.CountAsync(p => p.PlanId == planId))).ShouldBe(1);
        (await ClubsGrantCountAsync(onFull.Id)).ShouldBe(1);
        (await ClubsGrantCountAsync(noPlan.Id)).ShouldBe(0);
        var grantId = await ClubsGrantPublicIdAsync(onFull.Id);
        (await CountAsync(db => db.ChangeAuditEntries.CountAsync(
            e => e.EntityId == grantId && e.EntityType == nameof(TenantModule) && e.ActorUserId == null)))
            .ShouldBe(1);
    }

    [Test]
    public async Task ShouldChangeNothingWhenThereIsNoFullPlan()
    {
        var school = await TestApp.AddSchoolAsync("Clubs Unplanned", "clubs-unplanned.localhost");
        await TestApp.SubscribeAsync(school.Id, []);

        await RunBackfillAsync();

        (await ClubsGrantCountAsync(school.Id)).ShouldBe(0);
    }

    /// <summary>A Full plan as staging has it, without Clubs, with the school's subscription moved onto it.</summary>
    private static async Task<int> PutOnNewFullPlanAsync(int schoolId)
    {
        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var plan = Plan.Create(PricingCatalog.Full, "Full", "");
        db.Plans.Add(plan);
        await db.SaveChangesAsync();

        await db.Subscriptions
            .Where(s => s.SchoolId == schoolId)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.PlanId, plan.Id));

        return plan.Id;
    }

    /// <summary>Runs as the runtime role, which row-level security binds, to prove the statement sets the tenant itself (ADR-026).</summary>
    private static async Task RunBackfillAsync()
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await db.Database.ExecuteSqlAsync(FormattableStringFactory.Create(ClubsInFullPlan.BackfillSql));
    }

    private static Task<int> ClubsGrantCountAsync(int schoolId) => CountAsync(async db =>
    {
        var moduleId = await db.Modules.Where(m => m.Code == ModuleCode.Clubs).Select(m => m.Id).SingleAsync();
        return await db.TenantModules.CountAsync(t => t.SchoolId == schoolId && t.ModuleId == moduleId);
    });

    private static async Task<Guid> ClubsGrantPublicIdAsync(int schoolId)
    {
        using var scope = MasterScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var moduleId = await db.Modules.Where(m => m.Code == ModuleCode.Clubs).Select(m => m.Id).SingleAsync();

        return await db.TenantModules.Where(t => t.SchoolId == schoolId && t.ModuleId == moduleId).Select(t => t.PublicId).SingleAsync();
    }

    private static async Task<int> CountAsync(Func<ApplicationDbContext, Task<int>> count)
    {
        using var scope = MasterScope();
        return await count(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    private static IServiceScope MasterScope()
    {
        var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        return scope;
    }
}
