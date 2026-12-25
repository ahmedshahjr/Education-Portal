using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class HostelBuildingConfiguration : IEntityTypeConfiguration<HostelBuilding>
{
    public void Configure(EntityTypeBuilder<HostelBuilding> builder)
    {
        builder.Property(b => b.Name).HasMaxLength(HostelBuilding.NameMaxLength);
        builder.Property(b => b.MonthlyMessRate).HasPrecision(18, 2);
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
        builder.Property(r => r.MonthlyRate).HasPrecision(18, 2);
        builder.HasOne<Campus>().WithMany().HasForeignKey(r => r.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HostelBuilding>().WithMany().HasForeignKey(r => r.BuildingId).OnDelete(DeleteBehavior.Restrict);

        // A room number is unique per building.
        builder.HasIndex(r => new { r.SchoolId, r.BuildingId, r.RoomNumber }).IsUnique();
    }
}

/// <summary>The nightly roll call: one row per bed per day, so a bed is marked once a day (EDP-72).</summary>
public class HostelRollCallEntryConfiguration : IEntityTypeConfiguration<HostelRollCallEntry>
{
    public void Configure(EntityTypeBuilder<HostelRollCallEntry> builder)
    {
        builder.HasOne<Campus>().WithMany().HasForeignKey(e => e.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HostelRoom>().WithMany().HasForeignKey(e => e.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HostelBedAllocation>().WithMany().HasForeignKey(e => e.AllocationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(e => e.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.SchoolId, e.AllocationId, e.RollCallDate }).IsUnique();
    }
}

public class HostelBedAllocationConfiguration : IEntityTypeConfiguration<HostelBedAllocation>
{
    public void Configure(EntityTypeBuilder<HostelBedAllocation> builder)
    {
        builder.HasOne<Campus>().WithMany().HasForeignKey(a => a.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HostelRoom>().WithMany().HasForeignKey(a => a.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // A student holds at most one open bed. Closed beds are history and do not count.
        builder.HasIndex(a => a.StudentUserDetailsId)
            .IsUnique()
            .HasFilter("\"EndedOn\" IS NULL")
            .HasDatabaseName("UX_HostelBedAllocations_OpenStudent");

        // Counts the beds of a room (occupied beds against the capacity).
        builder.HasIndex(a => new { a.SchoolId, a.RoomId, a.EndedOn });
    }
}

public class HostelBuildingWardenConfiguration : IEntityTypeConfiguration<HostelBuildingWarden>
{
    public void Configure(EntityTypeBuilder<HostelBuildingWarden> builder)
    {
        builder.HasOne<Campus>().WithMany().HasForeignKey(w => w.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HostelBuilding>().WithMany().HasForeignKey(w => w.BuildingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(w => w.UserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // A person wardens a building once.
        builder.HasIndex(w => new { w.SchoolId, w.BuildingId, w.UserDetailsId }).IsUnique();
    }
}

public class HostelOutPassConfiguration : IEntityTypeConfiguration<HostelOutPass>
{
    public void Configure(EntityTypeBuilder<HostelOutPass> builder)
    {
        builder.Property(p => p.Reason).HasMaxLength(HostelOutPass.ReasonMaxLength);
        builder.Property(p => p.ConsentRecordedByAccountId).HasMaxLength(HostelOutPass.AccountIdMaxLength);
        builder.HasOne<Campus>().WithMany().HasForeignKey(p => p.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(p => p.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(p => p.GuardianUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // The gate of a boarder's exit: find the open passes of a campus quickly.
        builder.HasIndex(p => new { p.SchoolId, p.CampusId, p.Status });
    }
}
