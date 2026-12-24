using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

/// <summary>The school's document checklist (EDP-29): a name is listed once per school.</summary>
public class SchoolDocumentConfiguration : IEntityTypeConfiguration<SchoolDocument>
{
    public void Configure(EntityTypeBuilder<SchoolDocument> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(d => d.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(d => d.Name).IsRequired().HasMaxLength(SchoolDocument.NameMaxLength);
        builder.HasIndex(d => new { d.SchoolId, d.Name }).IsUnique();
    }
}
