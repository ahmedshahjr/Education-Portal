using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A substitute teacher who covers one lesson on one date, while the absent teacher is on approved leave (EDP-60). It is
/// for that date only and never changes the weekly timetable. Cancelling keeps the row for the record (the table
/// <c>SubstituteAssignments</c>). Owned by the school and covered by the tenant query filter (SEC-AUTHZ-03).
/// </summary>
public class SubstituteAssignment : BaseAuditableEntity, ITenantOwned
{
    public const int CancelReasonMaxLength = 500;

    private SubstituteAssignment()
    {
        // For EF Core.
    }

    private SubstituteAssignment(int schoolId, int campusId, int timetableSlotId, DateOnly date, int absentUserDetailsId, int substituteUserDetailsId)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        TimetableSlotId = timetableSlotId;
        Date = date;
        AbsentUserDetailsId = absentUserDetailsId;
        SubstituteUserDetailsId = substituteUserDetailsId;
        Status = SubstitutionStatus.Covered;
    }

    /// <summary>Creates a covering assignment. The caller checks the leave, the eligibility and the clashes.</summary>
    public static SubstituteAssignment Assign(int schoolId, int campusId, int timetableSlotId, DateOnly date, int absentUserDetailsId, int substituteUserDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timetableSlotId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(absentUserDetailsId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(substituteUserDetailsId);
        if (absentUserDetailsId == substituteUserDetailsId)
        {
            throw new ArgumentException("A teacher cannot substitute for themselves.", nameof(substituteUserDetailsId));
        }

        return new SubstituteAssignment(schoolId, campusId, timetableSlotId, date, absentUserDetailsId, substituteUserDetailsId);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int TimetableSlotId { get; private set; }

    /// <summary>The day the substitute covers. Only that day.</summary>
    public DateOnly Date { get; private set; }

    public int AbsentUserDetailsId { get; private set; }

    public int SubstituteUserDetailsId { get; private set; }

    public SubstitutionStatus Status { get; private set; }

    public string? CancelReason { get; private set; }

    /// <summary>Cancels a covering assignment with a reason. A cancelled assignment cannot be cancelled again.</summary>
    public void Cancel(string reason)
    {
        if (Status != SubstitutionStatus.Covered)
        {
            throw new InvalidOperationException("Only a covering substitute assignment can be cancelled.");
        }

        var trimmed = reason.Trim();
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("A cancellation needs a reason.", nameof(reason));
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, CancelReasonMaxLength, nameof(reason));
        Status = SubstitutionStatus.Cancelled;
        CancelReason = trimmed;
    }
}
