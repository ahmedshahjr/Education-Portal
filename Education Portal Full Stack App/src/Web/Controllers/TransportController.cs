using EducationPortal.Application.Transport.Commands.CreateTransportRoute;
using EducationPortal.Application.Transport.Commands.CreateVehicle;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Application.Transport.Queries.GetTransportRoutes;
using EducationPortal.Application.Transport.Queries.GetVehicles;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>School transport: the fleet and the routes of a campus (Transport module, EDP-71). The master tenant names the school with <c>schoolId</c>.</summary>
[Route("api/Transport")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class TransportController(
    IRequestRules rules,
    GetVehiclesQueryHandler getVehicles,
    CreateVehicleCommandHandler createVehicle,
    GetTransportRoutesQueryHandler getRoutes,
    CreateTransportRouteCommandHandler createRoute) : ApiControllerBase
{
    [HttpGet("vehicles")]
    [EndpointSummary("List vehicles")]
    [EndpointDescription("Returns the vehicles of the school's campuses, or of one campus, by plate. Needs the Transport module.")]
    public async Task<ActionResult<IReadOnlyList<VehicleDto>>> GetVehicles(Guid? schoolId, Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetVehiclesQuery { SchoolId = schoolId, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getVehicles.Handle(query, cancellationToken));
    }

    [HttpPost("vehicles")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add a vehicle")]
    [EndpointDescription("Adds a vehicle to a campus; plates are unique per campus. Needs the Transport module.")]
    public async Task<ActionResult<Guid>> CreateVehicle(Guid? schoolId, CreateVehicleCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await createVehicle.Handle(request, cancellationToken));
    }

    [HttpGet("routes")]
    [EndpointSummary("List routes")]
    [EndpointDescription("Returns the routes of the school's campuses, or of one campus, by name. Needs the Transport module.")]
    public async Task<ActionResult<IReadOnlyList<TransportRouteDto>>> GetRoutes(Guid? schoolId, Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetTransportRoutesQuery { SchoolId = schoolId, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRoutes.Handle(query, cancellationToken));
    }

    [HttpPost("routes")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add a route")]
    [EndpointDescription("Adds a transport route to a campus; names are unique per campus. Needs the Transport module.")]
    public async Task<ActionResult<Guid>> CreateRoute(Guid? schoolId, CreateTransportRouteCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await createRoute.Handle(request, cancellationToken));
    }
}
