using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class ApiTokenConfiguration : IEntityTypeConfiguration<ApiToken>
{
    public void Configure(EntityTypeBuilder<ApiToken> builder)
    {
        builder.ToTable("ApiTokens");
        builder.Property(t => t.Name).HasMaxLength(ApiToken.NameMaxLength).IsRequired();
        builder.Property(t => t.Prefix).HasMaxLength(ApiToken.PrefixLength).IsRequired();
        builder.Property(t => t.SecretHash).HasMaxLength(ApiToken.HashLength).IsRequired();
        builder.Property(t => t.SecurityStampHash).HasMaxLength(ApiToken.HashLength).IsRequired();
        builder.Property(t => t.UserId).HasMaxLength(ApiToken.UserIdMaxLength).IsRequired();
        builder.HasOne<School>().WithMany().HasForeignKey(t => t.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(t => new { t.SchoolId, t.Prefix }).IsUnique();
        builder.HasIndex(t => new { t.SchoolId, t.UserId });
    }
}
