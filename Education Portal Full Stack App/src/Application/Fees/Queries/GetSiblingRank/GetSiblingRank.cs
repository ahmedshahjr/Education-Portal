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

    public GetSiblingRankQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SiblingRankDto> Handle(GetSiblingRankQuery request, CancellationToken cancellationToken)
    {
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var profile = await _context.StudentProfiles.AsNoTracking()
            .SingleOrDefaultAsync(s => s.UserDetailsId == studentId, cancellationToken)
            ?? throw new NotFoundException(request.StudentId.ToString(), nameof(StudentProfile));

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
}
