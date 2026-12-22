using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A student's seat on a route, at one of its stops (EDP-71, table <c>transport.StudentTransportAllocations</c>). A student has at most
/// one open allocation (no <see cref="EndedOn"/>) at a time. Ending it releases the seat.
/// </summary>
public class StudentTransportAllocation : BaseAuditableEntity, ITenantOwned
{
    private StudentTransportAllocation()
    {
        // For EF Core.
    }

    private StudentTransportAllocation(int schoolId, int campusId, int studentUserDetailsId, int routeId, int routeStopId, DateOnly startedOn)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        StudentUserDetailsId = studentUserDetailsId;
        RouteId = routeId;
        RouteStopId = routeStopId;
        StartedOn = startedOn;
    }

    public static StudentTransportAllocation Create(int schoolId, int campusId, int studentUserDetailsId, int routeId, int routeStopId, DateOnly startedOn)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(routeId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(routeStopId);

        return new StudentTransportAllocation(schoolId, campusId, studentUserDetailsId, routeId, routeStopId, startedOn);
    }

    public void End(DateOnly endedOn)
    {
        if (EndedOn is not null)
        {
            throw new InvalidOperationException("The allocation has already ended.");
        }

        if (endedOn < StartedOn)
        {
            throw new ArgumentOutOfRangeException(nameof(endedOn), "An allocation cannot end before it starts.");
        }

        EndedOn = endedOn;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public int RouteId { get; private set; }

    public int RouteStopId { get; private set; }

    public DateOnly StartedOn { get; private set; }

    public DateOnly? EndedOn { get; private set; }
}
