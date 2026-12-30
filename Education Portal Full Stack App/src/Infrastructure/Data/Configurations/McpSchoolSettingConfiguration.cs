using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class McpSchoolSettingConfiguration : IEntityTypeConfiguration<McpSchoolSetting>
{
    public void Configure(EntityTypeBuilder<McpSchoolSetting> builder)
    {
        builder.ToTable("McpSchoolSettings");
        builder.HasOne<School>().WithMany().HasForeignKey(s => s.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(s => s.SchoolId).IsUnique();
    }
}
