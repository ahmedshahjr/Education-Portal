using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Queries.GetOfferLetter;

/// <summary>
/// The content of the admission offer letter of an enrolled enquiry (EDP-29): the school, the campus, the child, the admission
/// number and the academic year of the class. It is built on request from the saved records, so no copy is stored. Only an
/// enquiry that is Enrolled has a letter. Needs the Admissions module and the View right on the enquiry's campus.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetOfferLetterQuery
{
    /// <summary>The enquiry's public id.</summary>
    public Guid EnquiryId { get; init; }
}

/// <summary>The letter content. Rendered to a document by the Infrastructure layer; nothing here is formatted.</summary>
public sealed record OfferLetterDto(string SchoolName, string CampusName, string StudentName, string AdmissionNumber, string AcademicYear);

public class GetOfferLetterQueryValidator : AbstractValidator<GetOfferLetterQuery>
{
    public GetOfferLetterQueryValidator()
    {
        RuleFor(q => q.EnquiryId).NotEmpty();
    }
}

public class GetOfferLetterQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetOfferLetterQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<OfferLetterDto> Handle(GetOfferLetterQuery request, CancellationToken cancellationToken)
    {
        var enquiryId = await _context.AdmissionEnquiries.ResolveIdAsync(request.EnquiryId, cancellationToken);
        var enquiry = await _context.AdmissionEnquiries.AsNoTracking().FirstOrDefaultAsync(e => e.Id == enquiryId, cancellationToken)
            ?? throw new NotFoundException(request.EnquiryId.ToString(), nameof(AdmissionEnquiry));

        await _campusAccess.EnsureCampusAsync(enquiry.CampusId, ModuleCode.Admissions, AccessRight.View, cancellationToken);

        if (enquiry.Status != EnquiryStatus.Enrolled || enquiry.EnrolledUserDetailsId is not { } studentId)
        {
            throw new NotFoundException(request.EnquiryId.ToString(), nameof(AdmissionEnquiry));
        }

        var names = await (
            from student in _context.UserDetails.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on enquiry.CampusId equals campus.Id
            join school in _context.Schools.AsNoTracking() on enquiry.SchoolId equals school.Id
            where student.Id == studentId
            select new { student.FirstName, student.LastName, student.AdmissionNumber, CampusName = campus.Name, SchoolName = school.Name })
            .SingleAsync(cancellationToken);

        var academicYear = await (
            from enrolment in _context.Enrolments.AsNoTracking()
            join offering in _context.ClassOfferings.AsNoTracking() on enrolment.ClassOfferingId equals offering.Id
            where enrolment.StudentUserDetailsId == studentId
            select offering.AcademicYear)
            .FirstOrDefaultAsync(cancellationToken);

        return new OfferLetterDto(
            names.SchoolName,
            names.CampusName,
            $"{names.FirstName} {names.LastName}",
            names.AdmissionNumber ?? string.Empty,
            academicYear ?? string.Empty);
    }
}
