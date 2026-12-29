using System.Runtime.CompilerServices;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Data.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPortal.Application.FunctionalTests.Pricing;

/// <summary>The migration that puts Inventory in an existing Full plan (EDP-20).</summary>
public class InventoryInFullPlanTests : TestBase
{
    [Test]
    public async Task ShouldAddInventoryToAnExistingFullPlanOnceAndRecordTheChange()
    {
        await AddPlanAsync(PricingCatalog.Full);

        await RunAsync();
        await RunAsync();

        var (rows, entries) = await ReadAsync(PricingCatalog.Full);
        rows.ShouldBe(1);
        entries.ShouldBe(1);
    }

    [Test]
    public async Task ShouldLeaveOtherPlansAlone()
    {
        await AddPlanAsync(PricingCatalog.Starter);

        await RunAsync();

        (await ReadAsync(PricingCatalog.Starter)).Rows.ShouldBe(0);
    }

    private static async Task AddPlanAsync(string code)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (!await db.Modules.AnyAsync(m => m.Code == ModuleCode.Inventory))
        {
            db.Modules.Add(ModuleCatalog.CreateModules().Single(m => m.Code == ModuleCode.Inventory));
        }

        db.Plans.Add(Plan.Create(code, code, ""));
        await db.SaveChangesAsync();
    }

    private static async Task RunAsync()
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await db.Database.ExecuteSqlAsync(FormattableStringFactory.Create(InventoryInFullPlan.AddSql));
    }

    private static async Task<(int Rows, int Entries)> ReadAsync(string code)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var planId = await db.Plans.Where(p => p.Code == code).Select(p => p.Id).SingleAsync();
        var rows = await db.PlanModules.Where(m => m.PlanId == planId).ToListAsync();
        var ids = rows.Select(r => r.PublicId).ToList();
        var entries = await db.ChangeAuditEntries.CountAsync(e => ids.Contains(e.EntityId));

        return (rows.Count, entries);
    }
}
