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
        builder.Property(r => r.ApprovedBy).HasMaxLength(450);
        // An approval made while the route was being changed is refused (EDP-90).
        builder.Property(r => r.ChangeNumber).IsConcurrencyToken();
        builder.HasOne<Campus>().WithMany().HasForeignKey(r => r.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(r => r.VehicleId).OnDelete(DeleteBehavior.Restrict);

        // A route name is unique per campus.
        builder.HasIndex(r => new { r.SchoolId, r.CampusId, r.Name }).IsUnique();
    }
}

public class RouteStopConfiguration : IEntityTypeConfiguration<RouteStop>
{
    public void Configure(EntityTypeBuilder<RouteStop> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(RouteStop.NameMaxLength);
        builder.Property(s => s.MonthlyFee).HasPrecision(18, 2);
        builder.HasOne<TransportRoute>().WithMany().HasForeignKey(s => s.RouteId).OnDelete(DeleteBehavior.Restrict);

        // One stop per order position on a route.
        builder.HasIndex(s => new { s.SchoolId, s.RouteId, s.Sequence }).IsUnique();
    }
}

public class StudentTransportAllocationConfiguration : IEntityTypeConfiguration<StudentTransportAllocation>
{
    public void Configure(EntityTypeBuilder<StudentTransportAllocation> builder)
    {
        builder.HasOne<TransportRoute>().WithMany().HasForeignKey(a => a.RouteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RouteStop>().WithMany().HasForeignKey(a => a.RouteStopId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // A student holds one open seat at a time.
        builder.HasIndex(a => new { a.SchoolId, a.StudentUserDetailsId }).HasFilter("\"EndedOn\" IS NULL").IsUnique();
        builder.HasIndex(a => new { a.SchoolId, a.RouteId });
    }
}

public class StudentBoardingEventConfiguration : IEntityTypeConfiguration<StudentBoardingEvent>
{
    public void Configure(EntityTypeBuilder<StudentBoardingEvent> builder)
    {
        builder.HasOne<TransportRoute>().WithMany().HasForeignKey(e => e.RouteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentTransportAllocation>().WithMany().HasForeignKey(e => e.AllocationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.SchoolId, e.RouteId, e.RecordedAt });
    }
}

public class RouteDelayConfiguration : IEntityTypeConfiguration<RouteDelay>
{
    public void Configure(EntityTypeBuilder<RouteDelay> builder)
    {
        builder.Property(d => d.Reason).HasMaxLength(RouteDelay.ReasonMaxLength);
        builder.HasOne<TransportRoute>().WithMany().HasForeignKey(d => d.RouteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(d => new { d.SchoolId, d.RouteId });
    }
}
