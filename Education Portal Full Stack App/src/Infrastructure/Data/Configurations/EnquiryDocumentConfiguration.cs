using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

/// <summary>A checklist document received for an enquiry (EDP-29): one row per enquiry and document.</summary>
public class EnquiryDocumentConfiguration : IEntityTypeConfiguration<EnquiryDocument>
{
    public void Configure(EntityTypeBuilder<EnquiryDocument> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(d => d.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(d => d.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.Enquiry).WithMany().HasForeignKey(d => d.EnquiryId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(d => d.SchoolDocument).WithMany().HasForeignKey(d => d.SchoolDocumentId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => new { d.EnquiryId, d.SchoolDocumentId }).IsUnique();
    }
}
