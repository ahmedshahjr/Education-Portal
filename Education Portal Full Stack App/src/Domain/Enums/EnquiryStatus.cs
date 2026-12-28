namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where an admission enquiry is. Enrolled, Rejected and Closed are final. Stored as its number and sent over the API by name (ENG-ENUM-01..03): never change or
/// reuse a number, and never rename a member. Applied and Enrolled keep their names from the first release: Enrolled is the admitted state.
/// </summary>
public enum EnquiryStatus
{
    New = 1,
    Contacted = 2,
    VisitScheduled = 3,
    Applied = 4,
    Enrolled = 5,
    Closed = 6,

    /// <summary>The applicant has an entrance test or interview booked (EDP-28).</summary>
    TestScheduled = 7,

    /// <summary>The school declined the applicant. Needs a reason (EDP-28).</summary>
    Rejected = 8,
}
