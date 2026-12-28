using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A document the school has received for an enquiry, from its checklist (the table <c>EnquiryDocuments</c>, EDP-29). One row
/// per enquiry and document: a document is received once, and the row keeps the day it came in.
/// </summary>
public class EnquiryDocument : BaseAuditableEntity, ITenantOwned
{
    private EnquiryDocument()
    {
        // For EF Core.
        Enquiry = null!;
        SchoolDocument = null!;
    }

    /// <summary>Records that a checklist document was received for the enquiry. The document must belong to the enquiry's school.</summary>
    public static EnquiryDocument Create(AdmissionEnquiry enquiry, SchoolDocument document, DateTimeOffset receivedAt)
    {
        ArgumentNullException.ThrowIfNull(enquiry);
        ArgumentNullException.ThrowIfNull(document);

        if (document.SchoolId != enquiry.SchoolId)
        {
            throw new InvalidOperationException("A checklist document belongs to the enquiry's school.");
        }

        return new EnquiryDocument
        {
            SchoolId = enquiry.SchoolId,
            CampusId = enquiry.CampusId,
            Enquiry = enquiry,
            SchoolDocument = document,
            ReceivedAt = receivedAt,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int EnquiryId { get; private set; }

    public AdmissionEnquiry Enquiry { get; private set; }

    public int SchoolDocumentId { get; private set; }

    public SchoolDocument SchoolDocument { get; private set; }

    public DateTimeOffset ReceivedAt { get; private set; }
}
