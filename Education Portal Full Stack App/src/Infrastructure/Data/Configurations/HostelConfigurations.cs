using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class HostelBuildingConfiguration : IEntityTypeConfiguration<HostelBuilding>
{
    public void Configure(EntityTypeBuilder<HostelBuilding> builder)
    {
        builder.Property(b => b.Name).HasMaxLength(HostelBuilding.NameMaxLength);
        builder.HasOne<Campus>().WithMany().HasForeignKey(b => b.CampusId).OnDelete(DeleteBehavior.Restrict);

        // A building name is unique per campus.
        builder.HasIndex(b => new { b.SchoolId, b.CampusId, b.Name }).IsUnique();
    }
}

public class HostelRoomConfiguration : IEntityTypeConfiguration<HostelRoom>
{
    public void Configure(EntityTypeBuilder<HostelRoom> builder)
    {
        builder.Property(r => r.RoomNumber).HasMaxLength(HostelRoom.RoomNumberMaxLength);
        builder.HasOne<Campus>().WithMany().HasForeignKey(r => r.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HostelBuilding>().WithMany().HasForeignKey(r => r.BuildingId).OnDelete(DeleteBehavior.Restrict);

        // A room number is unique per building.
        builder.HasIndex(r => new { r.SchoolId, r.BuildingId, r.RoomNumber }).IsUnique();
    }
}
