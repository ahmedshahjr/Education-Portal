using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Commands.RecordEnquiryDocument;

/// <summary>
/// Records that a checklist document was received for an enquiry (EDP-29). A document is recorded once: a repeat call returns
/// the existing record. Needs the Admissions module and the Edit right on the enquiry's campus.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Edit)]
public record RecordEnquiryDocumentCommand
{
    public Guid EnquiryId { get; init; }

    public Guid DocumentId { get; init; }
}

public class RecordEnquiryDocumentCommandValidator : AbstractValidator<RecordEnquiryDocumentCommand>
{
    public RecordEnquiryDocumentCommandValidator()
    {
        RuleFor(c => c.EnquiryId).NotEmpty();
        RuleFor(c => c.DocumentId).NotEmpty();
    }
}

public class RecordEnquiryDocumentCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public RecordEnquiryDocumentCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(RecordEnquiryDocumentCommand request, CancellationToken cancellationToken)
    {
        // Looked up through the tenant-filtered queries, so another school's enquiry or document is a 404.
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.FirstAsync(e => e.Id == enquiryId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Admissions, AccessRight.Edit, cancellationToken);
        await EnquiryPeriod.EnsureOpenAsync(_context, _timeProvider, enquiry.CampusId, cancellationToken);
        EnquiryRules.EnsureNotWithdrawn(enquiry, nameof(request.EnquiryId));

        var documentId = await _context.SchoolDocuments.ResolveIdAsync(request.DocumentId, cancellationToken);
        var document = await _context.SchoolDocuments.FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken)
            ?? throw new NotFoundException(request.DocumentId.ToString(), nameof(SchoolDocument));

        var existing = await _context.EnquiryDocuments
            .AsNoTracking()
            .Where(r => r.EnquiryId == enquiry.Id && r.SchoolDocumentId == document.Id)
            .Select(r => r.PublicId)
            .FirstOrDefaultAsync(cancellationToken);
        if (existing != Guid.Empty)
        {
            return existing;
        }

        var record = EnquiryDocument.Create(enquiry, document, _timeProvider.GetUtcNow());
        _context.EnquiryDocuments.Add(record);

        // Once every checklist document is in, the child is no longer provisional, so the list and the reminders drop them.
        if (enquiry.EnrolledUserDetailsId is { } studentId)
        {
            await EndProvisionalWhenCompleteAsync(enquiry.Id, studentId, record, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return record.PublicId;
    }

    private async Task EndProvisionalWhenCompleteAsync(int enquiryId, int studentId, EnquiryDocument record, CancellationToken cancellationToken)
    {
        var checklist = await _context.SchoolDocuments.AsNoTracking().ToListAsync(cancellationToken);
        var received = (await _context.EnquiryDocuments.AsNoTracking()
            .Where(r => r.EnquiryId == enquiryId)
            .Select(r => r.SchoolDocumentId)
            .ToListAsync(cancellationToken))
            .ToHashSet();
        received.Add(record.SchoolDocumentId);

        if (AdmissionDocumentRules.MissingFrom(checklist, received).Count > 0)
        {
            return;
        }

        var provisional = await _context.Enrolments
            .Where(e => e.StudentUserDetailsId == studentId && e.ProvisionalUntil != null)
            .ToListAsync(cancellationToken);
        foreach (var enrolment in provisional)
        {
            enrolment.ClearProvisional();
        }
    }
}
