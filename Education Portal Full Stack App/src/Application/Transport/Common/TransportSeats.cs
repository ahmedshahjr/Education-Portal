using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Common;

/// <summary>Seat rules shared with other modules (EDP-71).</summary>
public static class TransportSeats
{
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
