using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A parent's interest in a school (the table <c>AdmissionEnquiries</c>). It arrives through the public form
/// (<see cref="EnquiryChannel.Online"/>) or is entered by staff after a call or a visit. The school follows it up
/// (<see cref="EnquiryFollowUp"/>), may book a <see cref="CampusVisit"/>, and moves it through <see cref="EnquiryStatus"/>.
/// </summary>
/// <remarks>
/// Holds personal data of a parent and a child, so it is collected sparingly (names, a phone number and the child's date of
/// birth, which the admission rules need), an online enquiry records the parent's consent, and it is deleted for real, not
/// soft-deleted, when the school erases it (student-data-privacy, SEC-PII-06: the retention period is still to be decided).
/// </remarks>
public class AdmissionEnquiry : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 100;
    public const int MessageMaxLength = 1000;
    public const int ClosingReasonMaxLength = 500;

    /// <summary>The youngest and the oldest child an enquiry may be for, in whole years on the day it is submitted (EDP-28).</summary>
    public const int MinChildAgeYears = 3;
    public const int MaxChildAgeYears = 30;

    private AdmissionEnquiry()
    {
        // For EF Core.
        Code = string.Empty;
        ChildName = string.Empty;
        ParentName = string.Empty;
        Phone = string.Empty;
    }

    /// <summary>
    /// Creates a new enquiry. The reference code (<c>ENQ-YYYY-NNNN</c>, made by the caller from the school's sequence), the
    /// child's date of birth, the child's and parent's names and a phone number are required; the email and message are
    /// optional. An online enquiry needs the time the parent gave consent to be contacted. The child must be
    /// <see cref="MinChildAgeYears"/> to <see cref="MaxChildAgeYears"/> years old on the day it is submitted.
    /// </summary>
    public static AdmissionEnquiry Create(
        int schoolId,
        int campusId,
        string code,
        ClassLevel? level,
        EnquiryChannel channel,
        DateOnly dateOfBirth,
        string childName,
        string parentName,
        string phone,
        string? email,
        string? message,
        DateTimeOffset? consentGivenAt,
        DateTimeOffset now,
        Guid? publicId = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);

        if (!EnquiryCode.IsValid(code))
        {
            throw new ArgumentException("An enquiry code has the form ENQ-YYYY-NNNN.", nameof(code));
        }

        if (level is { } known && !Enum.IsDefined(known))
        {
            throw new ArgumentOutOfRangeException(nameof(level));
        }

        if (!Enum.IsDefined(channel))
        {
            throw new ArgumentOutOfRangeException(nameof(channel));
        }

        if (!IsChildAgeInRange(dateOfBirth, DateOnly.FromDateTime(now.UtcDateTime)))
        {
            throw new ArgumentOutOfRangeException(nameof(dateOfBirth), "The child must be between 3 and 30 years old when the enquiry is submitted.");
        }

        if (channel == EnquiryChannel.Online && consentGivenAt is null)
        {
            throw new ArgumentException("An online enquiry needs the parent's consent to be contacted.", nameof(consentGivenAt));
        }

        var trimmedPhone = Required(phone, ContactRules.PhoneMaxLength, nameof(phone));
        if (!ContactRules.IsValidPhone(trimmedPhone))
        {
            throw new ArgumentException("A phone number has 7 to 15 digits and an optional leading +.", nameof(phone));
        }

        var trimmedEmail = email?.Trim();
        if (!string.IsNullOrEmpty(trimmedEmail) && !ContactRules.IsValidEmail(trimmedEmail))
        {
            throw new ArgumentException("The email address is not valid.", nameof(email));
        }

        var trimmedMessage = message?.Trim();
        if (!string.IsNullOrEmpty(trimmedMessage))
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedMessage.Length, MessageMaxLength, nameof(message));
        }

        return new AdmissionEnquiry
        {
            PublicId = publicId ?? Guid.CreateVersion7(),
            SchoolId = schoolId,
            CampusId = campusId,
            Code = code,
            Level = level,
            Channel = channel,
            Status = EnquiryStatus.New,
            DateOfBirth = dateOfBirth,
            ChildName = Required(childName, NameMaxLength, nameof(childName)),
            ParentName = Required(parentName, NameMaxLength, nameof(parentName)),
            Phone = trimmedPhone,
            Email = string.IsNullOrEmpty(trimmedEmail) ? null : trimmedEmail,
            Message = string.IsNullOrEmpty(trimmedMessage) ? null : trimmedMessage,
            ConsentGivenAt = consentGivenAt,
            SubmittedAt = now,
        };
    }

    /// <summary>True when the child is <see cref="MinChildAgeYears"/> to <see cref="MaxChildAgeYears"/> whole years old on <paramref name="onDate"/>.</summary>
    public static bool IsChildAgeInRange(DateOnly dateOfBirth, DateOnly onDate)
    {
        // Age 3 is reached on the third anniversary; age 31 on the thirty-first. Leap days follow AddYears.
        var youngest = onDate.AddYears(-MinChildAgeYears);
        var oldestAllowedBirth = onDate.AddYears(-(MaxChildAgeYears + 1));
        return dateOfBirth <= youngest && dateOfBirth > oldestAllowedBirth;
    }

    public int SchoolId { get; private set; }

    /// <summary>The reference the school quotes, <c>ENQ-YYYY-NNNN</c>, unique per school (EDP-28).</summary>
    public string Code { get; private set; }

    /// <summary>The campus the parent asked about, or <c>null</c> when no campus was named.</summary>
    public int CampusId { get; private set; }

    /// <summary>The class the parent asked about, when named.</summary>
    public ClassLevel? Level { get; private set; }

    public EnquiryChannel Channel { get; private set; }

    public EnquiryStatus Status { get; private set; }

    /// <summary>
    /// The child's date of birth. Required for every new enquiry; <c>null</c> only on rows saved before it was collected
    /// (the column is nullable in the database, and nothing is back-filled, EDP-28).
    /// </summary>
    public DateOnly? DateOfBirth { get; private set; }

    public string ChildName { get; private set; }

    public string ParentName { get; private set; }

    public string Phone { get; private set; }

    public string? Email { get; private set; }

    public string? Message { get; private set; }

    /// <summary>When the parent agreed to be contacted. Required for an online enquiry.</summary>
    public DateTimeOffset? ConsentGivenAt { get; private set; }

    public DateTimeOffset SubmittedAt { get; private set; }

    /// <summary>The staff member (a <see cref="UserDetails"/> of the same school) who handles the enquiry.</summary>
    public int? AssignedToUserDetailsId { get; private set; }

    public DateTimeOffset? ContactedAt { get; private set; }

    /// <summary>When the enquiry became <see cref="EnquiryStatus.Enrolled"/> or <see cref="EnquiryStatus.Closed"/>.</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    /// <summary>Why the enquiry was closed. Required whenever it is closed (EDP-29).</summary>
    public string? ClosingReason { get; private set; }

    /// <summary>Counts every change to the row. The save checks it, so two changes at once cannot both win (EDP-29).</summary>
    public int Version { get; private set; }

    /// <summary>The student (a <see cref="UserDetails"/> of the same school) this enquiry was admitted as (EDP-29).</summary>
    public int? EnrolledUserDetailsId { get; private set; }

    /// <summary>True once the enquiry is Enrolled, Rejected or Closed. All three are final.</summary>
    public bool IsFinished => IsFinal(Status);

    public void AssignTo(int userDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);
        EnsureOpen();
        AssignedToUserDetailsId = userDetailsId;
        Version++;
    }

    /// <summary>
    /// Admits the enquiry as the given student (EDP-29). Only the enrolment use case calls this, in the same save that creates
    /// the student, so the enquiry is never Enrolled without a student.
    /// </summary>
    public void Enrol(int studentUserDetailsId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        EnsureOpen();
        ContactedAt ??= now;
        ClosedAt = now;
        Status = EnquiryStatus.Enrolled;
        EnrolledUserDetailsId = studentUserDetailsId;
        Version++;
    }

    /// <summary>Whether nothing can change the enquiry any more: it is Enrolled, Rejected or Closed.</summary>
    public static bool IsFinal(EnquiryStatus status) => status is EnquiryStatus.Enrolled or EnquiryStatus.Rejected or EnquiryStatus.Closed;

    /// <summary>
    /// The order of the open steps: New, Contacted, VisitScheduled, Applied, TestScheduled. A school can skip a step but cannot go back.
    /// Final statuses have no position here.
    /// </summary>
    private static int PathPosition(EnquiryStatus status) => status switch
    {
        EnquiryStatus.New => 1,
        EnquiryStatus.Contacted => 2,
        EnquiryStatus.VisitScheduled => 3,
        EnquiryStatus.Applied => 4,
        EnquiryStatus.TestScheduled => 5,
        _ => int.MaxValue,
    };

    /// <summary>Whether moving an open enquiry from one step to another goes back on the path. Rejected and Closed never do.</summary>
    public static bool IsBackward(EnquiryStatus from, EnquiryStatus to) =>
        to is not (EnquiryStatus.Closed or EnquiryStatus.Rejected) && PathPosition(to) <= PathPosition(from);

    /// <summary>
    /// Moves the enquiry to <paramref name="next"/>. The open steps follow <see cref="PathPosition"/>; a school can skip a step
    /// but cannot go back. Rejected and Closed can be set from any open step, and both need a reason. Enrolled, Rejected and
    /// Closed are final.
    /// </summary>
    public void ChangeStatus(EnquiryStatus next, DateTimeOffset now, string? closingReason = null)
    {
        if (!Enum.IsDefined(next))
        {
            throw new ArgumentOutOfRangeException(nameof(next));
        }

        EnsureOpen();

        // Enrolment creates a student, so it goes through Enrol and never through a plain status change.
        if (next == EnquiryStatus.Enrolled)
        {
            throw new InvalidOperationException("An enquiry becomes Enrolled only through its enrolment.");
        }

        var ends = next is EnquiryStatus.Closed or EnquiryStatus.Rejected;
        if (IsBackward(Status, next))
        {
            throw new InvalidOperationException($"An enquiry cannot go from {Status} to {next}.");
        }

        // Any step after New, except ending the enquiry, means the school has been in touch.
        if (next is not EnquiryStatus.New && !ends)
        {
            ContactedAt ??= now;
        }

        if (ends)
        {
            ClosedAt = now;
            ClosingReason = Required(closingReason ?? string.Empty, ClosingReasonMaxLength, nameof(closingReason));
        }

        Status = next;
        Version++;
    }

    private void EnsureOpen()
    {
        if (IsFinished)
        {
            throw new InvalidOperationException("A finished enquiry cannot be changed.");
        }
    }

    private static string Required(string value, int maxLength, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        var trimmed = value.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, maxLength, name);
        return trimmed;
    }
}
