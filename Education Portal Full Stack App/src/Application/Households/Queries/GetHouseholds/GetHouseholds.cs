using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Households.Dtos;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Households.Queries.GetHouseholds;

/// <summary>
/// The school's households for the list (EDP-31): code, the primary guardian (the first with legal custody), their phone, the
/// number of linked students and the campuses of those students. Search matches the code, a guardian's name or phone, or a
/// linked student's name. MultiSiblingsOnly keeps the households with two or more students. CampusId keeps the households with
/// a student on that campus, which the user must be assigned to. Needs the Students module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.View)]
public record GetHouseholdsQuery
{
    /// <summary>Matches the household code, a guardian's name or phone, or a student's name. Optional.</summary>
    public string? Search { get; init; }

    /// <summary>Only households with two or more linked students. Optional.</summary>
    public bool MultiSiblingsOnly { get; init; }

    /// <summary>Only households with a student on this campus. Optional.</summary>
    public Guid? CampusId { get; init; }
}

public class GetHouseholdsQueryValidator : AbstractValidator<GetHouseholdsQuery>
{
    public GetHouseholdsQueryValidator()
    {
        RuleFor(q => q.Search).MaximumLength(Household.CodeMaxLength + UserDetails.NameMaxLength);
    }
}

public class GetHouseholdsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;

    public GetHouseholdsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<HouseholdListItemDto>> Handle(GetHouseholdsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var search = request.Search?.Trim().ToLowerInvariant();

        int? campusId = null;
        if (request.CampusId is { } campusGuid)
        {
            campusId = await _context.Campuses.ResolveIdAsync(campusGuid, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId.Value, cancellationToken);
        }

        var allowedCampuses = await _campusAccess.GetAllowedCampusIdsAsync(cancellationToken);

        var households = await _context.Households.AsNoTracking()
            .Where(h => h.SchoolId == schoolId)
            .OrderBy(h => h.Code)
            .Select(h => new { h.Id, h.PublicId, h.Code })
            .ToListAsync(cancellationToken);
        var householdIds = households.Select(h => h.Id).ToList();

        // The linked students of each household, with their names and campus memberships.
        var students = await (
            from profile in _context.StudentProfiles.AsNoTracking()
            where profile.SchoolId == schoolId && profile.HouseholdId != null && householdIds.Contains(profile.HouseholdId.Value)
            join person in _context.UserDetails.AsNoTracking() on profile.UserDetailsId equals person.Id
            select new { HouseholdId = profile.HouseholdId!.Value, person.Id, person.FirstName, person.LastName })
            .ToListAsync(cancellationToken);
        var studentIds = students.Select(s => s.Id).ToList();

        var memberships = await (
            from membership in _context.UserCampuses.AsNoTracking()
            where studentIds.Contains(membership.UserDetailsId)
            join campus in _context.Campuses.AsNoTracking() on membership.CampusId equals campus.Id
            select new { membership.UserDetailsId, membership.CampusId, campus.Name })
            .ToListAsync(cancellationToken);
        var campusesByStudent = memberships
            .Where(m => allowedCampuses is null || allowedCampuses.Contains(m.CampusId))
            .GroupBy(m => m.UserDetailsId)
            .ToDictionary(g => g.Key, g => g.Select(m => m.Name).ToList());

        // The primary guardian of each household: the first link with legal custody, by guardian name. A household whose
        // links have no custody set yet (an import leaves the flags off) shows its first guardian by name.
        var custodyLinks = await (
            from profile in _context.StudentProfiles.AsNoTracking()
            where profile.SchoolId == schoolId && profile.HouseholdId != null && householdIds.Contains(profile.HouseholdId.Value)
            join link in _context.ParentStudents.AsNoTracking() on profile.UserDetailsId equals link.StudentUserDetailsId
            join guardian in _context.UserDetails.AsNoTracking() on link.ParentUserDetailsId equals guardian.Id
            select new { HouseholdId = profile.HouseholdId!.Value, link.HasLegalCustody, guardian.FirstName, guardian.LastName, guardian.Phone })
            .ToListAsync(cancellationToken);
        var primary = custodyLinks
            .GroupBy(x => x.HouseholdId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.HasLegalCustody).ThenBy(x => x.FirstName).ThenBy(x => x.LastName).First());

        var items = households.Select(h =>
        {
            var members = students.Where(s => s.HouseholdId == h.Id).ToList();
            var campuses = members
                .SelectMany(s => campusesByStudent.TryGetValue(s.Id, out var names) ? names : Enumerable.Empty<string>())
                .Distinct()
                .Order()
                .ToList();
            primary.TryGetValue(h.Id, out var guardian);
            var name = guardian is null ? null : $"{guardian.FirstName} {guardian.LastName}".Trim();
            return new
            {
                Item = new HouseholdListItemDto(h.PublicId, h.Code, name, guardian?.Phone, members.Count, campuses),
                OnCampus = campusId is not int wanted || members.Any(s => memberOfCampus(s.Id, wanted)),
                StudentNames = members.Select(s => $"{s.FirstName} {s.LastName}"),
            };
        });

        return items
            .Where(i => !request.MultiSiblingsOnly || i.Item.LinkedStudentsCount >= 2)
            .Where(i => i.OnCampus)
            .Where(i => search is null || Matches(i.Item, i.StudentNames, search))
            .Select(i => i.Item)
            .ToList();

        bool memberOfCampus(int studentId, int campus) =>
            memberships.Any(m => m.UserDetailsId == studentId && m.CampusId == campus);
    }

    private static bool Matches(HouseholdListItemDto item, IEnumerable<string> studentNames, string search) =>
        item.Code.ToLowerInvariant().Contains(search)
        || (item.PrimaryGuardianName is not null && item.PrimaryGuardianName.ToLowerInvariant().Contains(search))
        || (item.PrimaryGuardianPhone is not null && item.PrimaryGuardianPhone.Contains(search))
        || studentNames.Any(n => n.ToLowerInvariant().Contains(search));
}
