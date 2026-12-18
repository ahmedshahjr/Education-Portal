using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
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
        builder.Property(c => c.Reason).IsRequired().HasMaxLength(FeeConcession.ReasonMaxLength);
        builder.Property(c => c.ProposedBy).IsRequired().HasMaxLength(FeeConcession.UserIdMaxLength);
        builder.Property(c => c.DecisionBy).HasMaxLength(FeeConcession.UserIdMaxLength);
        builder.Property(c => c.DecisionReason).HasMaxLength(FeeConcession.ReasonMaxLength);

        builder.HasIndex(c => new { c.SchoolId, c.CampusId, c.Status });
        builder.HasIndex(c => new { c.SchoolId, c.StudentUserDetailsId });
    }
}
