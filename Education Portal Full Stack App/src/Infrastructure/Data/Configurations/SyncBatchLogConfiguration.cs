using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class SyncBatchLogConfiguration : IEntityTypeConfiguration<SyncBatchLog>
{
    public void Configure(EntityTypeBuilder<SyncBatchLog> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(l => l.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(l => l.CampusId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => new { l.SchoolId, l.CampusId, l.Created });
        builder.HasIndex(l => new { l.SchoolId, l.BatchId });
    }
}
