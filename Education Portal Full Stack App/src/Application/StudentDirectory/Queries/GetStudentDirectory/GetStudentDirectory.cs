using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentDirectory.Common;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;

/// <summary>
/// The school's students, by name, for the directory (EDP-30). A student is listed when enrolled in a class on a campus the
/// user may view. The optional campus must be one of those campuses, or the request is refused. Needs the Students module
/// with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.View)]
public record GetStudentDirectoryQuery
{
    /// <summary>Matches part of the first, middle or last name. Optional.</summary>
    public string? Search { get; init; }

    /// <summary>Only students enrolled on this campus. Optional.</summary>
    public Guid? CampusId { get; init; }
}

public class GetStudentDirectoryQueryValidator : AbstractValidator<GetStudentDirectoryQuery>
{
    public GetStudentDirectoryQueryValidator()
    {
        RuleFor(q => q.Search).MaximumLength(UserDetails.NameMaxLength);
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).When(q => q.CampusId is not null);
    }
}

public class GetStudentDirectoryQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetStudentDirectoryQueryHandler(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<StudentDirectoryItemDto>> Handle(GetStudentDirectoryQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var search = request.Search?.Trim().ToLowerInvariant();

        // null means every campus: the school's administrators and the master tenant.
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Students, AccessRight.View, cancellationToken);

        int? requestedCampusId = null;
        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Students, AccessRight.View, cancellationToken);
            requestedCampusId = campusId;
        }

        // The students with an enrolment on a campus the request may see (and on the requested campus, when given).
        var enrolledStudentIds = _context.Enrolments
            .Join(_context.ClassOfferings, e => e.ClassOfferingId, o => o.Id, (e, o) => new { e.StudentUserDetailsId, o.CampusId })
            .Where(x => allowed == null || allowed.Contains(x.CampusId))
            .Where(x => requestedCampusId == null || x.CampusId == requestedCampusId)
            .Select(x => x.StudentUserDetailsId);

        // A teacher sees only the students on the rosters of their own sections.
        var teacherStudentIds = await StudentDirectoryAccess.TeacherRosterStudentIdsAsync(_context, _identityService, _user, cancellationToken);
        if (teacherStudentIds is not null)
        {
            enrolledStudentIds = enrolledStudentIds.Where(id => teacherStudentIds.Contains(id));
        }

        return await _context.StudentProfiles
            .AsNoTracking()
            .Where(s => s.SchoolId == schoolId && enrolledStudentIds.Contains(s.UserDetailsId))
            .Where(s => search == null || s.UserDetails.FirstName.ToLower().Contains(search)
                || (s.UserDetails.MiddleName != null && s.UserDetails.MiddleName.ToLower().Contains(search))
                || s.UserDetails.LastName.ToLower().Contains(search))
            .OrderBy(s => s.UserDetails.FirstName).ThenBy(s => s.UserDetails.LastName)
            .Select(s => new StudentDirectoryItemDto(
                s.UserDetails.PublicId,
                s.UserDetails.FirstName,
                s.UserDetails.MiddleName,
                s.UserDetails.LastName,
                s.ClassApplied,
                s.AdmissionDate,
                s.GuardianPhone))
            .ToListAsync(cancellationToken);
    }
}
