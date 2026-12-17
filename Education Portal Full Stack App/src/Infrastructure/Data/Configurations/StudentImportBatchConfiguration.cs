using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StudentImportBatchConfiguration : IEntityTypeConfiguration<StudentImportBatch>
{
    public void Configure(EntityTypeBuilder<StudentImportBatch> builder)
    {
        builder.ToTable("StudentImportBatches");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedOnAdd();
        builder.HasAlternateKey(b => b.PublicId);

        builder.Property(b => b.ErrorReport).HasColumnType("text");

        builder.HasIndex(b => new { b.SchoolId, b.CampusId, b.Created });
    }
}
