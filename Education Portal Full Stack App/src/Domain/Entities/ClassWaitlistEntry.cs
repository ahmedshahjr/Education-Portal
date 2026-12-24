using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A child waiting for a seat in a full class (the table <c>ClassWaitlistEntries</c>, EDP-29). The position is the order the
/// school offers the seats in: position 1 gets the next free seat. A child is on a class's waitlist once; the row is removed
/// with the enquiry.
/// </summary>
public class ClassWaitlistEntry : BaseAuditableEntity, ITenantOwned
{
    private ClassWaitlistEntry()
    {
        // For EF Core.
        Enquiry = null!;
        ClassOffering = null!;
    }

    /// <summary>Puts a child on the waitlist of a class on the enquiry's campus, at the given position (1 or more).</summary>
    public static ClassWaitlistEntry Create(AdmissionEnquiry enquiry, ClassOffering classOffering, int position, DateTimeOffset joinedAt)
    {
        ArgumentNullException.ThrowIfNull(enquiry);
        ArgumentNullException.ThrowIfNull(classOffering);
        ArgumentOutOfRangeException.ThrowIfLessThan(position, 1);

        if (enquiry.CampusId != classOffering.CampusId)
        {
            throw new InvalidOperationException("A waitlist is for a class on the enquiry's campus.");
        }

        return new ClassWaitlistEntry
        {
            SchoolId = enquiry.SchoolId,
            CampusId = enquiry.CampusId,
            Enquiry = enquiry,
            ClassOffering = classOffering,
            Position = position,
            JoinedAt = joinedAt,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int EnquiryId { get; private set; }

    public AdmissionEnquiry Enquiry { get; private set; }

    public int ClassOfferingId { get; private set; }

    public ClassOffering ClassOffering { get; private set; }

    /// <summary>The place in the line for this class, counted from 1.</summary>
    public int Position { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }
}
