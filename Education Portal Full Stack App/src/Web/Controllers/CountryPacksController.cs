using EducationPortal.Application.Common.Security;
using EducationPortal.Application.CountryPacks.Commands.AddClearanceRequirement;
using EducationPortal.Application.CountryPacks.Commands.RemoveClearanceRequirement;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Application.CountryPacks.Queries.GetClearanceRequirements;
using EducationPortal.Application.CountryPacks.Queries.GetCountryPackDetail;
using EducationPortal.Application.CountryPacks.Queries.GetCountryPacks;
using EducationPortal.Application.CountryPacks.Queries.GetSchoolCountryPack;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>
/// Country packs (EDP-26): the master portal's list, the clearances each pack requires of staff (EDP-53), and the current
/// school's bound pack (EDP-27).
/// </summary>
[Route("api/CountryPacks")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class CountryPacksController(
    IRequestRules rules,
    GetCountryPacksQueryHandler getCountryPacks,
    GetCountryPackDetailQueryHandler getCountryPackDetail,
    GetSchoolCountryPackQueryHandler getSchoolCountryPack,
    GetClearanceRequirementsQueryHandler getClearanceRequirements,
    AddClearanceRequirementCommandHandler addClearanceRequirement,
    RemoveClearanceRequirementCommandHandler removeClearanceRequirement) : ApiControllerBase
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

    [HttpGet("{code}/clearance-requirements")]
    [EndpointSummary("List the clearances a country pack requires")]
    [EndpointDescription("Returns the clearances staff of the pack's schools need before a gated duty. Master tenant only.")]
    public async Task<ActionResult<IReadOnlyList<ClearanceRequirementDto>>> GetClearanceRequirements(string code, CancellationToken cancellationToken)
    {
        var query = new GetClearanceRequirementsQuery { Code = code };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getClearanceRequirements.Handle(query, cancellationToken));
    }

    [HttpPost("{code}/clearance-requirements")]
    [ValidateAntiforgeryToken]
    [EndpointSummary("Require a clearance for a country pack")]
    [EndpointDescription("Adds a required clearance for both tracks, one track or one non-teaching department. Master tenant only.")]
    public async Task<ActionResult<Guid>> AddClearanceRequirement(string code, AddClearanceRequirementCommand command, CancellationToken cancellationToken)
    {
        var request = command with { Code = code };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await addClearanceRequirement.Handle(request, cancellationToken));
    }

    [HttpDelete("{code}/clearance-requirements/{id:guid}")]
    [ValidateAntiforgeryToken]
    [EndpointSummary("Stop requiring a clearance")]
    [EndpointDescription("Removes a required clearance from a country pack. Master tenant only.")]
    public async Task<IActionResult> RemoveClearanceRequirement(string code, Guid id, CancellationToken cancellationToken)
    {
        var command = new RemoveClearanceRequirementCommand { Code = code, Id = id };
        await rules.CheckAsync(command, cancellationToken);
        await removeClearanceRequirement.Handle(command, cancellationToken);
        return NoContent();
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
