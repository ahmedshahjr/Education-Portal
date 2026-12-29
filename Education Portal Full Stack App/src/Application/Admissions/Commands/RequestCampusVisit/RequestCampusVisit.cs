using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;

namespace EducationPortal.Application.Admissions.Commands.RequestCampusVisit;

/// <summary>Books a campus visit for an enquiry at a future time. Needs the Admissions module and the Edit right on the campus.</summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Edit)]
public record RequestCampusVisitCommand
{
    public Guid EnquiryId { get; init; }

    public Guid CampusId { get; init; }

    public DateTimeOffset ScheduledAt { get; init; }
}

public class RequestCampusVisitCommandValidator : AbstractValidator<RequestCampusVisitCommand>
{
    public RequestCampusVisitCommandValidator()
    {
        RuleFor(c => c.EnquiryId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.ScheduledAt).NotEmpty();
    }
}

public class RequestCampusVisitCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public RequestCampusVisitCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(RequestCampusVisitCommand request, CancellationToken cancellationToken)
    {
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.FirstAsync(e => e.Id == enquiryId, cancellationToken);
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        var campus = await _context.Campuses.FirstAsync(c => c.Id == campusId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(campus.Id, ModuleCode.Admissions, AccessRight.Edit, cancellationToken);
        await EnquiryPeriod.EnsureOpenAsync(_context, _timeProvider, enquiry.CampusId, cancellationToken);

        EnquiryRules.EnsureOpen(enquiry, nameof(request.EnquiryId));

        var now = _timeProvider.GetUtcNow();
        if (request.ScheduledAt <= now)
        {
            throw new ValidationException([new ValidationFailure(nameof(request.ScheduledAt), ValidationMessages.CampusVisitInPast)]);
        }

        var visit = CampusVisit.Request(enquiry, campus.Id, request.ScheduledAt, now);
        _context.CampusVisits.Add(visit);
        await _context.SaveChangesAsync(cancellationToken);

        return visit.PublicId;
    }
}
