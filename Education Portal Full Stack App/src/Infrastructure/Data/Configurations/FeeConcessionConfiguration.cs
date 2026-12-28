using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class FeeConcessionConfiguration : IEntityTypeConfiguration<FeeConcession>
{
    public void Configure(EntityTypeBuilder<FeeConcession> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(c => c.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(c => c.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(c => c.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(c => c.Value).HasPrecision(18, 4);
        builder.Property(c => c.AcademicYear).IsRequired().HasMaxLength(FeeConcession.AcademicYearMaxLength);
        builder.Property(c => c.Reason).IsRequired().HasMaxLength(FeeConcession.ReasonMaxLength);
        builder.Property(c => c.ProposedBy).IsRequired().HasMaxLength(FeeConcession.UserIdMaxLength);
        builder.Property(c => c.DecisionBy).HasMaxLength(FeeConcession.UserIdMaxLength);
        builder.Property(c => c.DecisionReason).HasMaxLength(FeeConcession.ReasonMaxLength);

        // The fee heads a concession names: deleted with the concession, and never revoked (a decided concession is kept).
        builder.HasMany(c => c.FeeHeads).WithOne().HasForeignKey(h => h.FeeConcessionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(c => c.FeeHeads).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(c => new { c.SchoolId, c.CampusId, c.Status });
        builder.HasIndex(c => new { c.SchoolId, c.StudentUserDetailsId });
    }
}
