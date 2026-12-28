using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Queries.GetProvisionalEnrolments;

/// <summary>
/// The children enrolled as provisional on one campus, with the date by which their missing documents must arrive (EDP-29).
/// Needs the Admissions module and the View right on the campus. Another school's campus is not found.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetProvisionalEnrolmentsQuery
{
    public Guid CampusId { get; init; }
}

public class GetProvisionalEnrolmentsQueryValidator : AbstractValidator<GetProvisionalEnrolmentsQuery>
{
    public GetProvisionalEnrolmentsQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEmpty();
    }
}

/// <summary>One provisional child: the class, the deadline, and whether the deadline has passed.</summary>
public record ProvisionalEnrolmentDto(Guid EnrolmentId, Guid StudentId, string StudentName, string AcademicYear, DateOnly ProvisionalUntil, bool IsOverdue);

public class GetProvisionalEnrolmentsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public GetProvisionalEnrolmentsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
    }

    public async Task<List<ProvisionalEnrolmentDto>> Handle(GetProvisionalEnrolmentsQuery request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Admissions, AccessRight.View, cancellationToken);

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        var rows = await (
            from e in _context.Enrolments.AsNoTracking()
            join o in _context.ClassOfferings.AsNoTracking() on e.ClassOfferingId equals o.Id
            join u in _context.UserDetails.AsNoTracking() on e.StudentUserDetailsId equals u.Id
            where o.CampusId == campusId && e.ProvisionalUntil != null
            orderby e.ProvisionalUntil, u.LastName, u.FirstName
            select new { e.PublicId, StudentId = u.PublicId, u.FirstName, u.LastName, o.AcademicYear, Until = e.ProvisionalUntil!.Value })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new ProvisionalEnrolmentDto(r.PublicId, r.StudentId, $"{r.FirstName} {r.LastName}", r.AcademicYear, r.Until, r.Until < today))
            .ToList();
    }
}
