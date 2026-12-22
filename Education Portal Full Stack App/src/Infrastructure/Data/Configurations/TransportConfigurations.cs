using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.Property(v => v.PlateNumber).HasMaxLength(Vehicle.PlateNumberMaxLength);
        builder.HasOne<Campus>().WithMany().HasForeignKey(v => v.CampusId).OnDelete(DeleteBehavior.Restrict);

        // A plate is unique per campus.
        builder.HasIndex(v => new { v.SchoolId, v.CampusId, v.PlateNumber }).IsUnique();
    }
}

public class TransportRouteConfiguration : IEntityTypeConfiguration<TransportRoute>
{
    public void Configure(EntityTypeBuilder<TransportRoute> builder)
    {
        builder.Property(r => r.Name).HasMaxLength(TransportRoute.NameMaxLength);
        builder.HasOne<Campus>().WithMany().HasForeignKey(r => r.CampusId).OnDelete(DeleteBehavior.Restrict);

        // A route name is unique per campus.
        builder.HasIndex(r => new { r.SchoolId, r.CampusId, r.Name }).IsUnique();
    }
}
