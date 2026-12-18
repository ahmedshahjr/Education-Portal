using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.Property(m => m.RecipientAccountId).IsRequired().HasMaxLength(OutboxMessage.RecipientMaxLength);
        builder.Property(m => m.Subject).IsRequired().HasMaxLength(OutboxMessage.SubjectMaxLength);
        builder.Property(m => m.Body).HasMaxLength(OutboxMessage.BodyMaxLength);
        builder.Property(m => m.SourceKey).IsRequired().HasMaxLength(OutboxMessage.SourceKeyMaxLength);
        builder.Property(m => m.LastError).HasMaxLength(OutboxMessage.ErrorMaxLength);

        // A source reaches each account once per channel, so a repeated enqueue cannot send a duplicate (idempotent).
        builder.HasIndex(m => new { m.SchoolId, m.RecipientAccountId, m.Channel, m.SourceKey }).IsUnique();
        builder.HasIndex(m => new { m.Status, m.NextAttemptAt });
    }
}
