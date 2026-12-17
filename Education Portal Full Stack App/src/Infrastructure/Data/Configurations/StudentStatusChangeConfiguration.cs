using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StudentStatusChangeConfiguration : IEntityTypeConfiguration<StudentStatusChange>
{
    public void Configure(EntityTypeBuilder<StudentStatusChange> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(c => c.SchoolId).OnDelete(DeleteBehavior.Cascade);

        // The person is never hard-deleted, so keep the history of a student.
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(c => c.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(c => c.Reason).IsRequired().HasMaxLength(StudentStatusChange.ReasonMaxLength);
        builder.Property(c => c.EffectiveDate).IsRequired();

        builder.HasIndex(c => new { c.SchoolId, c.StudentUserDetailsId, c.Created });
    }
}
