using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One boarding or drop-off of a student on a route, logged by the conductor (EDP-71, table <c>transport.StudentBoardingEvents</c>). The
/// event keeps the seat it was logged against, so a later change to the seat does not change the record.
/// </summary>
public class StudentBoardingEvent : BaseAuditableEntity, ITenantOwned
{
    private StudentBoardingEvent()
    {
        // For EF Core.
    }

    private StudentBoardingEvent(int schoolId, int campusId, int routeId, int allocationId, int studentUserDetailsId, BoardingKind kind, DateTimeOffset recordedAt)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        RouteId = routeId;
        AllocationId = allocationId;
        StudentUserDetailsId = studentUserDetailsId;
        Kind = kind;
        RecordedAt = recordedAt;
    }

    /// <summary>Creates a logged boarding or drop-off. Every id must be set; the kind is one of the two values.</summary>
    public static StudentBoardingEvent Create(int schoolId, int campusId, int routeId, int allocationId, int studentUserDetailsId, BoardingKind kind, DateTimeOffset recordedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(routeId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(allocationId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), "A boarding event is boarded or dropped.");
        }

        return new StudentBoardingEvent(schoolId, campusId, routeId, allocationId, studentUserDetailsId, kind, recordedAt);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int RouteId { get; private set; }

    /// <summary>The seat the event was logged against.</summary>
    public int AllocationId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public BoardingKind Kind { get; private set; }

    public DateTimeOffset RecordedAt { get; private set; }
}
