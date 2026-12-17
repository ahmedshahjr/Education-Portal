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
/// The school's households for the list (EDP-31): code, the primary guardian (the first with legal custody), their phone and
/// the number of linked students. Search matches the code or the guardian's name or phone. MultiSiblingsOnly keeps the
/// households with two or more students. Needs the Students module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.View)]
public record GetHouseholdsQuery
{
    /// <summary>Matches the household code, a guardian's name or phone. Optional.</summary>
    public string? Search { get; init; }

    /// <summary>Only households with two or more linked students. Optional.</summary>
    public bool MultiSiblingsOnly { get; init; }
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

    public GetHouseholdsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant)
    {
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<HouseholdListItemDto>> Handle(GetHouseholdsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var search = request.Search?.Trim().ToLowerInvariant();

        // Students per household, counted in the database.
        var studentCounts = _context.StudentProfiles
            .Where(s => s.SchoolId == schoolId && s.HouseholdId != null)
            .GroupBy(s => s.HouseholdId!.Value)
            .Select(g => new { HouseholdId = g.Key, Count = g.Count() });

        var rows = await _context.Households
            .AsNoTracking()
            .Where(h => h.SchoolId == schoolId)
            .GroupJoin(studentCounts, h => h.Id, c => c.HouseholdId, (h, counts) => new { h.Id, h.PublicId, h.Code, Count = counts.Select(c => c.Count).FirstOrDefault() })
            .Where(r => !request.MultiSiblingsOnly || r.Count >= 2)
            .OrderBy(r => r.Code)
            .Select(r => new { r.Id, r.PublicId, r.Code, r.Count })
            .ToListAsync(cancellationToken);

        // The primary guardian of each household: the first link with legal custody, by guardian name.
        var householdIds = rows.Select(r => r.Id).ToList();
        var custodyLinks = await (
            from profile in _context.StudentProfiles.AsNoTracking()
            where profile.SchoolId == schoolId && profile.HouseholdId != null && householdIds.Contains(profile.HouseholdId.Value)
            join link in _context.ParentStudents.AsNoTracking() on profile.UserDetailsId equals link.StudentUserDetailsId
            where link.HasLegalCustody
            join guardian in _context.UserDetails.AsNoTracking() on link.ParentUserDetailsId equals guardian.Id
            select new { HouseholdId = profile.HouseholdId!.Value, guardian.FirstName, guardian.LastName, guardian.Phone })
            .ToListAsync(cancellationToken);

        var primary = custodyLinks
            .GroupBy(x => x.HouseholdId)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.FirstName).ThenBy(x => x.LastName).First());

        var items = rows.Select(r =>
        {
            primary.TryGetValue(r.Id, out var guardian);
            var name = guardian is null ? null : $"{guardian.FirstName} {guardian.LastName}".Trim();
            return new HouseholdListItemDto(r.PublicId, r.Code, name, guardian?.Phone, r.Count);
        });

        if (search is not null)
        {
            items = items.Where(i => i.Code.ToLowerInvariant().Contains(search)
                || (i.PrimaryGuardianName is not null && i.PrimaryGuardianName.ToLowerInvariant().Contains(search))
                || (i.PrimaryGuardianPhone is not null && i.PrimaryGuardianPhone.Contains(search)));
        }

        return items.ToList();
    }
}
