using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Commands.AddEnquiryFollowUp;

/// <summary>Records a call, an email, a visit or a note about an enquiry. Needs the Admissions module and the Edit right.</summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Edit)]
public record AddEnquiryFollowUpCommand
{
    public Guid EnquiryId { get; init; }

    public FollowUpKind Kind { get; init; }

    public string Note { get; init; } = string.Empty;

    public DateTimeOffset? OccurredAt { get; init; }

    /// <summary>When the next contact is planned, when the school books one (EDP-28). Optional.</summary>
    public DateTimeOffset? ScheduledFor { get; init; }
}

public class AddEnquiryFollowUpCommandValidator : AbstractValidator<AddEnquiryFollowUpCommand>
{
    public AddEnquiryFollowUpCommandValidator()
    {
        RuleFor(c => c.EnquiryId).NotEmpty();
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Note).NotEmpty().MaximumLength(EnquiryFollowUp.NoteMaxLength);
    }
}

public class AddEnquiryFollowUpCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public AddEnquiryFollowUpCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task Handle(AddEnquiryFollowUpCommand request, CancellationToken cancellationToken)
    {
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.FirstAsync(e => e.Id == enquiryId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Admissions, AccessRight.Edit, cancellationToken);
        await EnquiryPeriod.EnsureOpenAsync(_context, _timeProvider, enquiry.CampusId, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, enquiry.CampusId, DataLockSection.AdmissionsEnquiries, DataLockRules.Today(_timeProvider), cancellationToken);

        EnquiryRules.EnsureOpen(enquiry, nameof(request.EnquiryId));

        var followUp = EnquiryFollowUp.Create(enquiry, request.Kind, request.Note, request.OccurredAt ?? _timeProvider.GetUtcNow(), request.ScheduledFor);
        _context.EnquiryFollowUps.Add(followUp);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
