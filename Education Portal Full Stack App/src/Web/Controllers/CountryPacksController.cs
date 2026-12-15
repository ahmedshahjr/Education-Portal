using EducationPortal.Application.Common.Security;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Application.CountryPacks.Queries.GetCountryPacks;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Master portal: the country packs (EDP-26), read-only in Phase 1. Master tenant administrators only (SEC-AUTHZ-07).</summary>
[Route("api/CountryPacks")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class CountryPacksController(IRequestRules rules, GetCountryPacksQueryHandler getCountryPacks) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List country packs")]
    [EndpointDescription("Returns the country packs with their version and whether each is active. Read-only in Phase 1. Master tenant only.")]
    public async Task<ActionResult<IReadOnlyList<CountryPackDto>>> GetCountryPacks(CancellationToken cancellationToken)
    {
        var query = new GetCountryPacksQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getCountryPacks.Handle(query, cancellationToken));
    }
}
