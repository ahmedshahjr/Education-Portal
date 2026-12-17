using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class TransferCertificateConfiguration : IEntityTypeConfiguration<TransferCertificate>
{
    public void Configure(EntityTypeBuilder<TransferCertificate> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(t => t.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(t => t.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(t => t.Number).IsRequired().HasMaxLength(TransferCertificate.NumberMaxLength);
        builder.Property(t => t.IssuedOn).IsRequired();

        // A certificate number is unique within a school, so two certificates can never share one.
        builder.HasIndex(t => new { t.SchoolId, t.Number }).IsUnique();
    }
}
