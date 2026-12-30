using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Common;

/// <summary>Seat rules shared with other modules (EDP-71).</summary>
public static class TransportSeats
{
    /// <summary>
    /// A student is on a campus when assigned to it or enrolled in one of its classes, the same students the directory lists for it.
    /// </summary>
    public static async Task<bool> IsOnCampusAsync(IApplicationDbContext context, int studentUserDetailsId, int campusId, CancellationToken cancellationToken) =>
        await context.UserCampuses.AnyAsync(uc => uc.UserDetailsId == studentUserDetailsId && uc.CampusId == campusId, cancellationToken)
        || await (
            from e in context.Enrolments
            join o in context.ClassOfferings on e.ClassOfferingId equals o.Id
            where e.StudentUserDetailsId == studentUserDetailsId && o.CampusId == campusId
            select e.Id).AnyAsync(cancellationToken);

    /// <summary>
    /// Locks the vehicle's row until the transaction ends and returns the open seats of every route that runs it. A new seat and a lower
    /// seat count both call this first, so two requests at once can never seat more students than the vehicle holds (EDP-71 hard seat cap).
    /// </summary>
    public static async Task<int> LockAndCountOpenAsync(IApplicationDbContext context, int vehicleId, CancellationToken cancellationToken)
    {
        // A no-op update takes the row lock; the count below then sees the other request's seat once it commits.
        await context.Vehicles.Where(v => v.Id == vehicleId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.SeatCapacity, v => v.SeatCapacity), cancellationToken);

        return await (
            from a in context.StudentTransportAllocations
            join r in context.TransportRoutes on a.RouteId equals r.Id
            where r.VehicleId == vehicleId && a.EndedOn == null
            select a.Id).CountAsync(cancellationToken);
    }

    /// <summary>
    /// Ends the open seat of a student who leaves the school (withdrawal or transfer out). The seat ends on the day the change takes
    /// effect, or on the day it was given when that is later. Does nothing when the student holds no seat. The caller saves the context.
    /// </summary>
    public static async Task ReleaseStudentSeatAsync(IApplicationDbContext context, int studentUserDetailsId, DateOnly endedOn, CancellationToken cancellationToken)
    {
        var open = await context.StudentTransportAllocations
            .Where(a => a.StudentUserDetailsId == studentUserDetailsId && a.EndedOn == null)
            .ToListAsync(cancellationToken);
        foreach (var seat in open)
        {
            seat.End(endedOn < seat.StartedOn ? seat.StartedOn : endedOn);
        }
    }
}
