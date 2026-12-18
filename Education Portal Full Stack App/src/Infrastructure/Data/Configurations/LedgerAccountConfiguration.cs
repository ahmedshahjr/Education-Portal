using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

// The chart of accounts (EDP-44). Account numbers are unique within a school. The parent link is restricted, so an
// account with children cannot be deleted by accident.

public class LedgerAccountConfiguration : IEntityTypeConfiguration<LedgerAccount>
{
    public void Configure(EntityTypeBuilder<LedgerAccount> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(a => a.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(a => a.ParentId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.Code).IsRequired().HasMaxLength(LedgerAccount.CodeMaxLength);
        builder.Property(a => a.Name).IsRequired().HasMaxLength(LedgerAccount.NameMaxLength);

        // The school index also serves the SchoolId foreign key, and the parent index serves the ParentId one (ENG-EF-09).
        builder.HasIndex(a => new { a.SchoolId, a.Code }).IsUnique();
        builder.HasIndex(a => a.ParentId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_LedgerAccounts_Tier", $"\"Tier\" BETWEEN 1 AND {LedgerAccount.MaxTier}");
            t.HasCheckConstraint(
                "CK_LedgerAccounts_Code",
                $"\"Code\" ~ '^[0-9]{{{LedgerAccount.CodeMinLength},{LedgerAccount.CodeMaxLength}}}$'");
        });
    }
}
