using EducationPortal.Application.Common.Security;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Application.CountryPacks.Queries.GetCountryPackDetail;
using EducationPortal.Application.CountryPacks.Queries.GetCountryPacks;
using EducationPortal.Application.CountryPacks.Queries.GetSchoolCountryPack;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Country packs (EDP-26): the master portal's read-only list, and the current school's bound pack (EDP-27).</summary>
[Route("api/CountryPacks")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class CountryPacksController(
    IRequestRules rules,
    GetCountryPacksQueryHandler getCountryPacks,
    GetCountryPackDetailQueryHandler getCountryPackDetail,
    GetSchoolCountryPackQueryHandler getSchoolCountryPack) : ApiControllerBase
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

    [HttpGet("{code}/{version:int}")]
    [EndpointSummary("Get one country pack")]
    [EndpointDescription("Returns one country pack version with its identity documents, regional terms and bound school count. Master tenant only.")]
    public async Task<ActionResult<CountryPackDetailDto>> GetCountryPack(string code, int version, CancellationToken cancellationToken)
    {
        var query = new GetCountryPackDetailQuery { Code = code, Version = version };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getCountryPackDetail.Handle(query, cancellationToken));
    }

    [HttpGet("current")]
    [EndpointSummary("Get the current school's country pack")]
    [EndpointDescription("Returns the country pack the signed-in school is bound to, or 204 No Content when it has none yet. Any signed-in user of the school.")]
    public async Task<ActionResult<SchoolCountryPackDto>> GetCurrentSchoolCountryPack(CancellationToken cancellationToken)
    {
        var query = new GetSchoolCountryPackQuery();
        await rules.CheckAsync(query, cancellationToken);
        var pack = await getSchoolCountryPack.Handle(query, cancellationToken);
        return pack is null ? NoContent() : Ok(pack);
    }
}
