using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class FeeConcessionFeeHeadConfiguration : IEntityTypeConfiguration<FeeConcessionFeeHead>
{
    public void Configure(EntityTypeBuilder<FeeConcessionFeeHead> builder)
    {
        builder.ToTable("FeeConcessionFeeHeads");

        builder.HasOne<School>().WithMany().HasForeignKey(h => h.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<FeeHead>().WithMany().HasForeignKey(h => h.FeeHeadId).OnDelete(DeleteBehavior.Restrict);

        // A concession names a fee head once; a head is named by many concessions.
        builder.HasIndex(h => new { h.FeeConcessionId, h.FeeHeadId }).IsUnique();
        builder.HasIndex(h => h.FeeHeadId);
        builder.HasIndex(h => h.SchoolId);
    }
}
