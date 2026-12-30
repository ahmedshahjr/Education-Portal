using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.CountryPacks.Queries.GetClearanceRequirements;

/// <summary>The clearances a country pack requires of staff (EDP-53). Master tenant administrators only.</summary>
[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record GetClearanceRequirementsQuery
{
    public string Code { get; init; } = string.Empty;
}

public class GetClearanceRequirementsQueryHandler(IApplicationDbContext context)
{
    public async Task<IReadOnlyList<ClearanceRequirementDto>> Handle(GetClearanceRequirementsQuery request, CancellationToken cancellationToken)
    {
        var code = await CountryPackLookup.RequireCodeAsync(context, request.Code, cancellationToken);

        return await context.CountryClearanceRequirements
            .AsNoTracking()
            .Where(r => r.PackCode == code)
            .OrderBy(r => r.Type).ThenBy(r => r.Track).ThenBy(r => r.Department)
            .Select(r => new ClearanceRequirementDto(r.PublicId, r.Type, r.Track, r.Department))
            .ToListAsync(cancellationToken);
    }
}
