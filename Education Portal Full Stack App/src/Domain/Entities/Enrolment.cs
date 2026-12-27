using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>A student of the school in a class offering (the table <c>Enrolments</c>). A student is enrolled once per class.</summary>
public class Enrolment : BaseAuditableEntity, ITenantOwned
{
    private Enrolment()
    {
        // For EF Core.
    }

    private Enrolment(int schoolId, int studentUserDetailsId, int classOfferingId)
    {
        SchoolId = schoolId;
        StudentUserDetailsId = studentUserDetailsId;
        ClassOfferingId = classOfferingId;
    }

    public static Enrolment Create(int schoolId, int studentUserDetailsId, int classOfferingId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(classOfferingId);

        return new Enrolment(schoolId, studentUserDetailsId, classOfferingId);
    }

    public int SchoolId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public int ClassOfferingId { get; private set; }

    /// <summary>Where the enrolment stands. Only an <see cref="EnrolmentStatus.Active"/> enrolment can be promoted or graduated.</summary>
    public EnrolmentStatus Status { get; private set; } = EnrolmentStatus.Active;

    /// <summary>The enrolment this one continues from at a year-end promotion, or <c>null</c> for a first enrolment.</summary>
    public int? PreviousEnrolmentId { get; private set; }

    /// <summary>
    /// The date by which the student's missing non-critical admission documents must arrive, or <c>null</c> when the student is
    /// not provisional (EDP-29).
    /// </summary>
    public DateOnly? ProvisionalUntil { get; private set; }

    /// <summary>Marks the enrolment provisional until the given date: a critical document is in, a non-critical one is still missing.</summary>
    public void MarkProvisional(DateOnly until)
    {
        ProvisionalUntil = until;
    }

    /// <summary>Ends the provisional admission: every document the school asks for has arrived (EDP-29).</summary>
    public void ClearProvisional()
    {
        ProvisionalUntil = null;
    }

    /// <summary>The longest roll number the school can give a student (letters and digits as the school writes them).</summary>
    public const int RollNumberMaxLength = 20;

    /// <summary>The student's roll number in this class, or <c>null</c> when none is given. Unique within the class offering.</summary>
    public string? RollNumber { get; private set; }

    /// <summary>
    /// Sets or clears the roll number. A blank value clears it. Refused when it is longer than <see cref="RollNumberMaxLength"/>.
    /// Uniqueness within the class is checked by the use case and by the unique index.
    /// </summary>
    public void AssignRollNumber(string? rollNumber)
    {
        var trimmed = rollNumber?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            RollNumber = null;
            return;
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, RollNumberMaxLength, nameof(rollNumber));
        RollNumber = trimmed;
    }

    /// <summary>
    /// Closes this enrolment as <see cref="EnrolmentStatus.Completed"/> and returns the next-year enrolment in
    /// <paramref name="nextClassOfferingId"/>, chained to this one. Refused unless this enrolment is active.
    /// </summary>
    public Enrolment ContinueInto(int nextClassOfferingId)
    {
        EnsureActive();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(nextClassOfferingId);

        Status = EnrolmentStatus.Completed;
        return new Enrolment(SchoolId, StudentUserDetailsId, nextClassOfferingId) { PreviousEnrolmentId = Id };
    }

    /// <summary>
    /// Closes this enrolment as <see cref="EnrolmentStatus.Transferred"/> and returns the enrolment in
    /// <paramref name="targetClassOfferingId"/>, chained to this one. Refused unless this enrolment is active.
    /// </summary>
    public Enrolment TransferTo(int targetClassOfferingId)
    {
        EnsureActive();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetClassOfferingId);

        Status = EnrolmentStatus.Transferred;
        return new Enrolment(SchoolId, StudentUserDetailsId, targetClassOfferingId) { PreviousEnrolmentId = Id };
    }

    /// <summary>Closes this enrolment as <see cref="EnrolmentStatus.Graduated"/>. Terminal. Refused unless this enrolment is active.</summary>
    public void Graduate()
    {
        EnsureActive();
        Status = EnrolmentStatus.Graduated;
    }

    /// <summary>True while the enrolment is still open for the school year.</summary>
    public bool IsActive => Status == EnrolmentStatus.Active;

    private void EnsureActive()
    {
        if (Status != EnrolmentStatus.Active)
        {
            throw new InvalidOperationException($"An enrolment that is {Status} cannot move to this state.");
        }
    }
}
