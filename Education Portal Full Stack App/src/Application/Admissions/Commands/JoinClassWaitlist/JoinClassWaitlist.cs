using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Commands.JoinClassWaitlist;

/// <summary>
/// Puts an enquiry's child on the waitlist of a full class on the enquiry's campus (EDP-29). A child is on a class's waitlist
/// once: a repeat call returns the existing place. A class with a free seat is refused, because the child is enrolled instead.
/// Needs the Admissions module and the Edit right on the enquiry's campus.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Edit)]
public record JoinClassWaitlistCommand
{
    public Guid EnquiryId { get; init; }

    public Guid ClassOfferingId { get; init; }
}

public class JoinClassWaitlistCommandValidator : AbstractValidator<JoinClassWaitlistCommand>
{
    public JoinClassWaitlistCommandValidator()
    {
        RuleFor(c => c.EnquiryId).NotEmpty();
        RuleFor(c => c.ClassOfferingId).NotEmpty();
    }
}

public class JoinClassWaitlistCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public JoinClassWaitlistCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(JoinClassWaitlistCommand request, CancellationToken cancellationToken)
    {
        // Looked up through the tenant-filtered queries, so another school's enquiry or class is a 404.
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.FirstAsync(e => e.Id == enquiryId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Admissions, AccessRight.Edit, cancellationToken);
        await EnquiryPeriod.EnsureOpenAsync(_context, _timeProvider, enquiry.CampusId, cancellationToken);

        if (enquiry.Status is EnquiryStatus.Enrolled or EnquiryStatus.Closed)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.EnquiryId), ValidationMessages.EnquiryClosedCannotEnrol)]);
        }

        var classOfferingId = await _context.ClassOfferings.ResolveIdAsync(request.ClassOfferingId, cancellationToken);
        var offering = await _context.ClassOfferings.FirstOrDefaultAsync(
            o => o.Id == classOfferingId && o.CampusId == enquiry.CampusId, cancellationToken)
            ?? throw new NotFoundException(request.ClassOfferingId.ToString(), nameof(ClassOffering));

        // A repeat call gets the place the child already has, even if a seat has been freed since.
        var existing = await _context.ClassWaitlistEntries
            .AsNoTracking()
            .Where(w => w.EnquiryId == enquiry.Id && w.ClassOfferingId == offering.Id)
            .Select(w => w.PublicId)
            .FirstOrDefaultAsync(cancellationToken);
        if (existing != Guid.Empty)
        {
            return existing;
        }

        if (offering.SeatsAvailable > 0)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.ClassOfferingId), ValidationMessages.ClassHasFreeSeat)]);
        }

        var lastPosition = await _context.ClassWaitlistEntries
            .AsNoTracking()
            .Where(w => w.ClassOfferingId == offering.Id)
            .MaxAsync(w => (int?)w.Position, cancellationToken) ?? 0;

        var entry = ClassWaitlistEntry.Create(enquiry, offering, lastPosition + 1, _timeProvider.GetUtcNow());
        _context.ClassWaitlistEntries.Add(entry);
        await _context.SaveChangesAsync(cancellationToken);

        return entry.PublicId;
    }
}
