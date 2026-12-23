using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The purchase cost, purchase date and warranty end of a serialized asset (EDP-68, PR #448). The cost maps to numeric(18,2) and both
/// dates to date. The column types come from the Npgsql model built without connecting, so no database is needed here. The values
/// round-trip through PostgreSQL in the functional tests (ShouldStoreThePurchaseCostAndDatesAndShowThemInTheRegister).
/// </summary>
public class InventoryUnitConfigurationTests
{
    [Test]
    public void ShouldMapThePurchaseCostToNumericEighteenTwo()
    {
        using var context = new InventoryModelContext();

        var cost = context.Model.FindEntityType(typeof(InventoryUnit))!.FindProperty(nameof(InventoryUnit.PurchaseCost))!;

        cost.ClrType.ShouldBe(typeof(decimal?));
        cost.GetColumnType().ShouldBe("numeric(18,2)");
    }

    [Test]
    public void ShouldMapThePurchaseAndWarrantyDatesToDateColumns()
    {
        using var context = new InventoryModelContext();
        var entity = context.Model.FindEntityType(typeof(InventoryUnit))!;

        foreach (var name in new[] { nameof(InventoryUnit.PurchasedOn), nameof(InventoryUnit.WarrantyExpiresOn) })
        {
            var property = entity.FindProperty(name)!;
            property.ClrType.ShouldBe(typeof(DateOnly?), name);
            property.GetColumnType().ShouldBe("date", name);
        }
    }

    private sealed class InventoryModelContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
            optionsBuilder.UseNpgsql("Host=unused");

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<InventoryUnit>().Ignore(u => u.DomainEvents);
            modelBuilder.ApplyConfiguration(new InventoryUnitConfiguration());

            // The foreign keys point at the school, campus and person tables. Those entities are not needed for the columns
            // checked here, and their own configurations (for example the school's colour value object) are not applied.
            modelBuilder.Ignore<School>();
            modelBuilder.Ignore<Campus>();
            modelBuilder.Ignore<UserDetails>();
        }
    }
}
