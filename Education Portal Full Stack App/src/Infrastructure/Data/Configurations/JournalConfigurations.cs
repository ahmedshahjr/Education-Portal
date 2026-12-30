using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

// Journal vouchers (EDP-45). A posted entry is never changed, so the database refuses a second reversal of one entry and
// a line that has both a debit and a credit, or neither.

public class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(e => e.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(e => e.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<JournalEntry>().WithMany().HasForeignKey(e => e.ReversesId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.Number).IsRequired().HasMaxLength(JournalEntry.NumberMaxLength);
        builder.Property(e => e.Narration).IsRequired().HasMaxLength(JournalEntry.NarrationMaxLength);
        builder.Property(e => e.ReversalReason).HasMaxLength(JournalEntry.ReasonMaxLength);
        builder.Property(e => e.Amount).HasPrecision(18, 2);

        // Two approvals, or an approval and a reversal, at the same moment: the second save is refused (EDP-90).
        builder.Property(e => e.ApprovedBy).HasMaxLength(450);
        builder.Property(e => e.ApprovedAt).IsConcurrencyToken();
        builder.Property(e => e.Status).IsConcurrencyToken();

        builder.HasMany(e => e.Lines).WithOne().HasForeignKey(l => l.JournalEntryId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Numbers are unique in the school. Each entry is reversed at most once. The school index serves the SchoolId key;
        // the campus and reversal indexes serve their foreign keys (ENG-EF-09).
        builder.HasIndex(e => new { e.SchoolId, e.Number }).IsUnique();
        builder.HasIndex(e => e.CampusId);
        builder.HasIndex(e => e.ReversesId).IsUnique().HasFilter("\"ReversesId\" IS NOT NULL");

        builder.ToTable(t => t.HasCheckConstraint("CK_JournalEntries_Amount", "\"Amount\" > 0"));
    }
}

public class JournalLineConfiguration : IEntityTypeConfiguration<JournalLine>
{
    public void Configure(EntityTypeBuilder<JournalLine> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(l => l.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(l => l.LedgerAccountId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(l => l.Debit).HasPrecision(18, 2);
        builder.Property(l => l.Credit).HasPrecision(18, 2);

        builder.HasIndex(l => l.JournalEntryId);
        builder.HasIndex(l => l.LedgerAccountId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "CK_JournalLines_OneSide",
                "(\"Debit\" > 0 AND \"Credit\" = 0) OR (\"Credit\" > 0 AND \"Debit\" = 0)");
        });
    }
}

public class JournalEntryAttachmentConfiguration : IEntityTypeConfiguration<JournalEntryAttachment>
{
    public void Configure(EntityTypeBuilder<JournalEntryAttachment> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(a => a.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(a => a.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<JournalEntry>().WithMany().HasForeignKey(a => a.JournalEntryId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(a => a.FileName).HasMaxLength(HomeworkFileRules.FileNameMaxLength);
        builder.Property(a => a.ContentType).HasMaxLength(100);
        builder.Property(a => a.Sha256).HasMaxLength(64);

        builder.HasIndex(a => new { a.SchoolId, a.JournalEntryId });
        builder.HasIndex(a => a.CampusId);
        builder.HasIndex(a => a.JournalEntryId);
    }
}
