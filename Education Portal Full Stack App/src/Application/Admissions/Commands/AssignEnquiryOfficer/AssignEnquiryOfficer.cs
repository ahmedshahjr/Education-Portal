using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Commands.AssignEnquiryOfficer;

/// <summary>
/// Gives an enquiry to a staff member (EDP-28). The officer must be a principal, teacher or other staff member (not a student
/// or a parent) and must be assigned to the enquiry's campus. Needs the Admissions module and the Edit right on that campus.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.Edit)]
public record AssignEnquiryOfficerCommand
{
    public Guid EnquiryId { get; init; }

    /// <summary>The staff member's public id (a UserDetails of the same school).</summary>
    public Guid OfficerId { get; init; }
}

public class AssignEnquiryOfficerCommandValidator : AbstractValidator<AssignEnquiryOfficerCommand>
{
    public AssignEnquiryOfficerCommandValidator()
    {
        RuleFor(c => c.EnquiryId).NotEmpty();
        RuleFor(c => c.OfficerId).NotEmpty();
    }
}

public class AssignEnquiryOfficerCommandHandler
{
    private static readonly UserType[] StaffTypes = [UserType.Principal, UserType.Teacher, UserType.Staff];

    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public AssignEnquiryOfficerCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task Handle(AssignEnquiryOfficerCommand request, CancellationToken cancellationToken)
    {
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.FirstAsync(e => e.Id == enquiryId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Admissions, AccessRight.Edit, cancellationToken);
        await EnquiryPeriod.EnsureOpenAsync(_context, _timeProvider, enquiry.CampusId, cancellationToken);

        EnquiryRules.EnsureOpen(enquiry, nameof(request.EnquiryId));

        var officerId = await _context.UserDetails.ResolveIdAsync(request.OfficerId, cancellationToken);
        var officer = await _context.UserDetails.FirstAsync(u => u.Id == officerId, cancellationToken);
        if (!StaffTypes.Contains(officer.UserType))
        {
            throw new ValidationException([new ValidationFailure(nameof(request.OfficerId), ValidationMessages.EnquiryOfficerNotStaff)]);
        }

        var assignedToCampus = await _context.UserCampuses
            .AsNoTracking()
            .AnyAsync(u => u.UserDetailsId == officerId && u.CampusId == enquiry.CampusId, cancellationToken);
        if (!assignedToCampus)
        {
            throw new ValidationException([new ValidationFailure(nameof(request.OfficerId), ValidationMessages.EnquiryOfficerNotOnCampus)]);
        }

        enquiry.AssignTo(officerId);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
