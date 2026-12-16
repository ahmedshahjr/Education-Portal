using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;

/// <summary>
/// Moves an enquiry forward through its status path (it cannot go back, and a finished enquiry cannot change). Needs the
/// Admissions module and the Edit right on the enquiry's campus.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Edit)]
public record ChangeEnquiryStatusCommand
{
    public Guid EnquiryId { get; init; }

    public EnquiryStatus Status { get; init; }
}

public class ChangeEnquiryStatusCommandValidator : AbstractValidator<ChangeEnquiryStatusCommand>
{
    public ChangeEnquiryStatusCommandValidator()
    {
        RuleFor(c => c.EnquiryId).NotEmpty();
        RuleFor(c => c.Status).IsInEnum();
    }
}

public class ChangeEnquiryStatusCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public ChangeEnquiryStatusCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task Handle(ChangeEnquiryStatusCommand request, CancellationToken cancellationToken)
    {
        // Looked up through the tenant-filtered query, so another school's enquiry is a 404.
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.FirstAsync(e => e.Id == enquiryId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Admissions, AccessRight.Edit, cancellationToken);

        enquiry.ChangeStatus(request.Status, _timeProvider.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
    }
}
