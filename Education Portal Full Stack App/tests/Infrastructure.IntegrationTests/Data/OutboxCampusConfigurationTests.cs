using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The optional campus of an outbox message (EDP-48): a nullable column, a foreign key to the campus that refuses to delete a
/// campus still in use (Restrict), and an index on the school and the campus for the delivery log filter. The filter and the
/// row-level security are covered by the functional tests, which run the migration on PostgreSQL.
/// </summary>
public class OutboxCampusConfigurationTests
{
    [Test]
    public void ShouldStoreTheCampusAsAnOptionalColumn()
    {
        var entity = MapOutboxMessage();

        entity.FindProperty(nameof(OutboxMessage.CampusId))!.IsNullable.ShouldBeTrue();
    }

    [Test]
    public void ShouldRestrictDeletingACampusThatHasMessages()
    {
        var entity = MapOutboxMessage();

        var foreignKey = entity.GetForeignKeys().Single(fk => fk.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(OutboxMessage.CampusId) }));
        foreignKey.PrincipalEntityType.ClrType.ShouldBe(typeof(Campus));
        foreignKey.DeleteBehavior.ShouldBe(DeleteBehavior.Restrict);
    }

    [Test]
    public void ShouldIndexTheSchoolAndTheCampusForTheDeliveryLog()
    {
        var entity = MapOutboxMessage();

        entity.GetIndexes().ShouldContain(i => !i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(OutboxMessage.SchoolId), nameof(OutboxMessage.CampusId) }));
    }

    private static IMutableEntityType MapOutboxMessage()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new OutboxMessageConfiguration());
        return builder.Model.FindEntityType(typeof(OutboxMessage))!;
    }
}
