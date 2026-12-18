using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The journal tables (EDP-45): voucher numbers are unique within a school, each entry is reversed at most once, and a line
/// holds a debit or a credit but not both. The database enforces the last two with a unique index and a check constraint.
/// </summary>
public class JournalConfigurationTests
{
    [Test]
    public void ShouldKeepNumbersUniqueAndReverseOnlyOnce()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new JournalEntryConfiguration());

        var entity = builder.Model.FindEntityType(typeof(JournalEntry))!;
        entity.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(JournalEntry.SchoolId), nameof(JournalEntry.Number) }));
        entity.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(JournalEntry.ReversesId) }));
    }

    [Test]
    public void ShouldLimitNarrationAndReason()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new JournalEntryConfiguration());

        var entity = builder.Model.FindEntityType(typeof(JournalEntry))!;
        entity.FindProperty(nameof(JournalEntry.Narration))!.GetMaxLength().ShouldBe(JournalEntry.NarrationMaxLength);
        entity.FindProperty(nameof(JournalEntry.ReversalReason))!.GetMaxLength().ShouldBe(JournalEntry.ReasonMaxLength);
    }
}
