using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Queries.GetEnquiryDocuments;

/// <summary>
/// The school's checklist with what has been received for one enquiry (EDP-29). Needs the Admissions module and the View right
/// on the enquiry's campus. Another school's enquiry is not found.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetEnquiryDocumentsQuery
{
    public Guid EnquiryId { get; init; }
}

/// <summary>One checklist document, and whether and when the enquiry has it.</summary>
public record EnquiryDocumentStatusDto(Guid DocumentId, string Name, bool IsCritical, bool Received, DateTimeOffset? ReceivedAt);

public class GetEnquiryDocumentsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetEnquiryDocumentsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<List<EnquiryDocumentStatusDto>> Handle(GetEnquiryDocumentsQuery request, CancellationToken cancellationToken)
    {
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.AsNoTracking().FirstAsync(e => e.Id == enquiryId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Admissions, AccessRight.View, cancellationToken);

        var receipts = await _context.EnquiryDocuments
            .AsNoTracking()
            .Where(r => r.EnquiryId == enquiry.Id)
            .ToDictionaryAsync(r => r.SchoolDocumentId, r => r.ReceivedAt, cancellationToken);

        var documents = await _context.SchoolDocuments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);

        return documents
            .Select(d =>
            {
                var received = receipts.TryGetValue(d.Id, out var receivedAt);
                return new EnquiryDocumentStatusDto(d.PublicId, d.Name, d.IsCritical, received, received ? receivedAt : null);
            })
            .ToList();
    }
}
