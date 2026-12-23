using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Commands.CreateHostelBuilding;
using EducationPortal.Application.Hostel.Commands.CreateHostelRoom;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Application.Hostel.Queries.GetHostelBuildings;
using EducationPortal.Application.Hostel.Queries.GetHostelRooms;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Hostel buildings and rooms of a campus (Hostel module, EDP-72). The master tenant names the school with <c>schoolId</c>.</summary>
[Route("api/Hostel")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class HostelController(
    IRequestRules rules,
    GetHostelBuildingsQueryHandler getBuildings,
    CreateHostelBuildingCommandHandler createBuilding,
    GetHostelRoomsQueryHandler getRooms,
    CreateHostelRoomCommandHandler createRoom) : ApiControllerBase
{
    [HttpGet("buildings")]
    [EndpointSummary("List hostel buildings")]
    [EndpointDescription("Returns the hostel buildings of the school's campuses, or of one campus, by name. Needs the Hostel module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HostelBuildingDto>>> GetBuildings(Guid? schoolId, Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetHostelBuildingsQuery { SchoolId = schoolId, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getBuildings.Handle(query, cancellationToken));
    }

    [HttpPost("buildings")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add a hostel building")]
    [EndpointDescription("Adds a hostel building to a campus; names are unique per campus. Needs the Hostel module and the Create right.")]
    public async Task<ActionResult<Guid>> CreateBuilding(Guid? schoolId, CreateHostelBuildingCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await createBuilding.Handle(request, cancellationToken));
    }

    [HttpGet("rooms")]
    [EndpointSummary("List hostel rooms")]
    [EndpointDescription("Returns the rooms of one building, or of every building the user may see, by room number. Needs the Hostel module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HostelRoomDto>>> GetRooms(Guid? schoolId, Guid? buildingId, CancellationToken cancellationToken)
    {
        var query = new GetHostelRoomsQuery { SchoolId = schoolId, BuildingId = buildingId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRooms.Handle(query, cancellationToken));
    }

    [HttpPost("buildings/{id:guid}/rooms")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add a hostel room")]
    [EndpointDescription("Adds a room to a hostel building; room numbers are unique per building and the bed capacity is at least one. Needs the Hostel module and the Create right.")]
    public async Task<ActionResult<Guid>> CreateRoom(Guid? schoolId, Guid id, CreateHostelRoomCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, BuildingId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await createRoom.Handle(request, cancellationToken));
    }
}
