using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetSiblingRank;

/// <summary>
/// The sibling rank of a student in its household (EDP-40): the active students of the household ordered by admission date,
/// then by the internal id so the order is the same on every run. The sibling discount of a fee schedule applies from rank 2.
/// Needs the Fees module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetSiblingRankQuery
{
    /// <summary>The student's person public id.</summary>
    public Guid StudentId { get; init; }
}

public class GetSiblingRankQueryValidator : AbstractValidator<GetSiblingRankQuery>
{
    public GetSiblingRankQueryValidator()
    {
        RuleFor(q => q.StudentId).NotEqual(Guid.Empty);
    }
}

public class GetSiblingRankQueryHandler
{
    private readonly IApplicationDbContext _context;

    private readonly ICampusAccess _campusAccess;

    public GetSiblingRankQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<SiblingRankDto> Handle(GetSiblingRankQuery request, CancellationToken cancellationToken)
    {
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var profile = await _context.StudentProfiles.AsNoTracking()
            .SingleOrDefaultAsync(s => s.UserDetailsId == studentId, cancellationToken)
            ?? throw new NotFoundException(request.StudentId.ToString(), nameof(StudentProfile));
        await EnsureStudentOnAllowedCampusAsync(studentId, cancellationToken);

        if (profile.HouseholdId is not { } householdId)
        {
            return new SiblingRankDto(request.StudentId, 1, 1);
        }

        var members = await _context.StudentProfiles.AsNoTracking()
            .Where(s => s.HouseholdId == householdId && s.Status == StudentStatus.Active)
            .OrderBy(s => s.AdmissionDate).ThenBy(s => s.Id)
            .Select(s => s.UserDetailsId)
            .ToListAsync(cancellationToken);

        var index = members.IndexOf(studentId);

        // A student who is not active has no rank among the active siblings: it counts as the last one.
        var rank = index < 0 ? members.Count + 1 : index + 1;
        var size = index < 0 ? members.Count + 1 : members.Count;
        return new SiblingRankDto(request.StudentId, rank, size);
    }

    /// <summary>A user limited to some campuses sees only students assigned to, or enrolled on, one of them.</summary>
    private async Task EnsureStudentOnAllowedCampusAsync(int studentId, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.View, cancellationToken);
        if (allowed is null)
        {
            return;
        }

        var onCampus = await _context.UserCampuses.AnyAsync(c => c.UserDetailsId == studentId && allowed.Contains(c.CampusId), cancellationToken)
            || await _context.Enrolments
                .Join(_context.ClassOfferings, e => e.ClassOfferingId, o => o.Id, (e, o) => new { e.StudentUserDetailsId, o.CampusId })
                .AnyAsync(x => x.StudentUserDetailsId == studentId && allowed.Contains(x.CampusId), cancellationToken);
        if (!onCampus)
        {
            throw new ForbiddenAccessException();
        }
    }
}
