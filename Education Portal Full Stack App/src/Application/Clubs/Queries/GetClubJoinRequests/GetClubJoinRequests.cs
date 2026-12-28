using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Clubs.Queries.GetClubJoinRequests;

/// <summary>A pending request from a student to join a club (EDP-17). StudentId is the person id the student directory uses.</summary>
public sealed record ClubJoinRequestDto(Guid Id, Guid ClubId, string ClubName, Guid CampusId, Guid StudentId, string StudentName, DateTimeOffset RequestedAt);

/// <summary>
/// The pending requests from students to join the school's clubs, oldest first, optionally for one club (EDP-17). A user limited to
/// some campuses sees only their campuses' requests. Needs the Academic setup module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.View)]
[Authorize(Module = ModuleCode.Clubs)]
public record GetClubJoinRequestsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this club's requests, or every club's when left out.</summary>
    public Guid? ClubId { get; init; }
}

public class GetClubJoinRequestsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetClubJoinRequestsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<ClubJoinRequestDto>> Handle(GetClubJoinRequestsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.AcademicSetup, AccessRight.View, cancellationToken);

        return await (
            from req in _context.ClubJoinRequests.AsNoTracking()
            join club in _context.Clubs.AsNoTracking() on req.ClubId equals club.Id
            join campus in _context.Campuses.AsNoTracking() on club.CampusId equals campus.Id
            join student in _context.UserDetails.AsNoTracking() on req.StudentUserDetailsId equals student.Id
            where req.SchoolId == schoolId
                && req.DecidedAt == null
                && (request.ClubId == null || club.PublicId == request.ClubId)
                && (allowed == null || allowed.Contains(club.CampusId))
            orderby req.RequestedAt, req.Id
            select new ClubJoinRequestDto(
                req.PublicId,
                club.PublicId,
                club.Name,
                campus.PublicId,
                student.PublicId,
                student.FirstName + " " + student.LastName,
                req.RequestedAt))
            .ToListAsync(cancellationToken);
    }
}
