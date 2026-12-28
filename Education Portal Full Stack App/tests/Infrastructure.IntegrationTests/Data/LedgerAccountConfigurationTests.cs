using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The chart of accounts table (EDP-44): account numbers are unique within a school, the tier is limited to four, and the
/// number is digits only. The database enforces the last two with check constraints.
/// </summary>
public class LedgerAccountConfigurationTests
{
    [Test]
    public void ShouldKeepOneNumberPerSchool()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new LedgerAccountConfiguration());

        var entity = builder.Model.FindEntityType(typeof(LedgerAccount))!;
        var index = entity.GetIndexes().Single(i => i.Properties.Select(p => p.Name).SequenceEqual([nameof(LedgerAccount.SchoolId), nameof(LedgerAccount.Code)]));

        index.IsUnique.ShouldBeTrue();
        entity.FindProperty(nameof(LedgerAccount.Code))!.GetMaxLength().ShouldBe(LedgerAccount.CodeMaxLength);
        entity.FindProperty(nameof(LedgerAccount.Name))!.GetMaxLength().ShouldBe(LedgerAccount.NameMaxLength);
    }

    [Test]
    public void ShouldIndexTheParentLink()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new LedgerAccountConfiguration());

        var entity = builder.Model.FindEntityType(typeof(LedgerAccount))!;
        entity.GetIndexes().ShouldContain(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(LedgerAccount.ParentId) }));
    }
}
