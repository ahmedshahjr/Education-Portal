using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Commands.AllocateHostelBed;
using EducationPortal.Application.Hostel.Commands.AuthorizeHostelOutPass;
using EducationPortal.Application.Hostel.Commands.RequestHostelOutPass;
using EducationPortal.Application.Hostel.Commands.ReturnHostelOutPass;
using EducationPortal.Application.Hostel.Queries.GetHostelOutPasses;
using EducationPortal.Application.Hostel.Commands.AssignHostelWarden;
using EducationPortal.Application.Hostel.Queries.GetHostelWardens;
using EducationPortal.Application.Hostel.Commands.CreateHostelBuilding;
using EducationPortal.Application.Hostel.Commands.CreateHostelRoom;
using EducationPortal.Application.Hostel.Commands.DeleteHostelBuilding;
using EducationPortal.Application.Hostel.Commands.DeleteHostelRoom;
using EducationPortal.Application.Hostel.Commands.RecordHostelRollCall;
using EducationPortal.Application.Hostel.Commands.UpdateHostelBuilding;
using EducationPortal.Application.Hostel.Commands.UpdateHostelRoom;
using EducationPortal.Application.Hostel.Commands.TransferHostelBed;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Application.Hostel.Queries.GetHostelBedAllocations;
using EducationPortal.Application.Hostel.Queries.GetHostelBuildings;
using EducationPortal.Application.Hostel.Queries.GetHostelRollCall;
using EducationPortal.Application.Hostel.Queries.GetHostelRooms;
using EducationPortal.Application.Hostel.Queries.GetHostelStudentRollCalls;
using EducationPortal.Domain.Enums;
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
    CreateHostelRoomCommandHandler createRoom,
    GetHostelBedAllocationsQueryHandler getAllocations,
    AllocateHostelBedCommandHandler allocateBed,
    TransferHostelBedCommandHandler transferBed,
    AssignHostelWardenCommandHandler assignWarden,
    GetHostelWardensQueryHandler getWardens,
    UpdateHostelBuildingCommandHandler updateBuilding,
    DeleteHostelBuildingCommandHandler deleteBuilding,
    UpdateHostelRoomCommandHandler updateRoom,
    DeleteHostelRoomCommandHandler deleteRoom,
    GetHostelRollCallQueryHandler getRollCall,
    GetHostelStudentRollCallsQueryHandler getStudentRollCalls,
    RecordHostelRollCallCommandHandler recordRollCall,
    RequestHostelOutPassCommandHandler requestOutPass,
    GetHostelOutPassesQueryHandler getOutPasses,
    AuthorizeHostelOutPassCommandHandler authorizeOutPass,
    ReturnHostelOutPassCommandHandler returnOutPass) : ApiControllerBase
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

    [HttpGet("rooms/{id:guid}/roll-call")]
    [EndpointSummary("Get today's roll call of a room")]
    [EndpointDescription("Lists the open beds of a room with today's roll call mark. Needs the Hostel module and the View right on the room's campus.")]
    public async Task<ActionResult<IReadOnlyList<HostelRollCallRowDto>>> GetRollCall(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetHostelRollCallQuery { SchoolId = schoolId, RoomId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRollCall.Handle(query, cancellationToken));
    }

    [HttpGet("students/{id:guid}/roll-calls")]
    [EndpointSummary("A boarder's roll call history")]
    [EndpointDescription("Returns the student's past roll call marks, newest first, from the campuses the user may view. Needs the Hostel module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HostelStudentRollCallDto>>> GetStudentRollCalls(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetHostelStudentRollCallsQuery { SchoolId = schoolId, StudentId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getStudentRollCalls.Handle(query, cancellationToken));
    }

    [HttpPost("rooms/{id:guid}/roll-call")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Record today's roll call of a room")]
    [EndpointDescription("Marks each open bed of a room present or absent for today, once. Needs the Hostel module and the Create right on the room's campus.")]
    public async Task<ActionResult<int>> RecordRollCall(Guid? schoolId, Guid id, RecordHostelRollCallCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, RoomId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await recordRollCall.Handle(request, cancellationToken));
    }

    [HttpGet("allocations")]
    [EndpointSummary("List hostel bed allocations")]
    [EndpointDescription("Returns the beds of one room, or of every room the user may see: open beds first. Needs the Hostel module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HostelBedAllocationDto>>> GetAllocations(Guid? schoolId, Guid? roomId, CancellationToken cancellationToken)
    {
        var query = new GetHostelBedAllocationsQuery { SchoolId = schoolId, RoomId = roomId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getAllocations.Handle(query, cancellationToken));
    }

    [HttpPost("allocations")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Give a student a bed")]
    [EndpointDescription("Gives an active student enrolled on the room's campus a bed in a room with a free bed. A student holds one open bed. Needs the Hostel module and the Create right.")]
    public async Task<ActionResult<Guid>> AllocateBed(Guid? schoolId, AllocateHostelBedCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await allocateBed.Handle(request, cancellationToken));
    }

    [HttpPost("students/{studentId:guid}/transfer")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Transfer a student to another bed")]
    [EndpointDescription("Closes the student's open bed and opens one in another room with a free bed, in one step. Needs the Hostel module and the Edit right.")]
    public async Task<ActionResult<Guid>> TransferBed(Guid? schoolId, Guid studentId, TransferHostelBedCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, StudentId = studentId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await transferBed.Handle(request, cancellationToken));
    }

    [HttpGet("buildings/{id:guid}/wardens")]
    [EndpointSummary("List hostel building wardens")]
    [EndpointDescription("Returns the staff named as wardens of one hostel building, by name. Needs the Hostel module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HostelWardenDto>>> GetWardens(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetHostelWardensQuery { SchoolId = schoolId, BuildingId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getWardens.Handle(query, cancellationToken));
    }

    [HttpPost("buildings/{id:guid}/wardens")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Name a warden of a hostel building")]
    [EndpointDescription("Names a staff member with a verified police clearance as warden of the building. Needs the Hostel module and the Edit right.")]
    public async Task<ActionResult<Guid>> AssignWarden(Guid? schoolId, Guid id, AssignHostelWardenCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, BuildingId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await assignWarden.Handle(request, cancellationToken));
    }

    [HttpPut("buildings/{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Edit a hostel building")]
    [EndpointDescription("Renames a hostel building or changes its gender policy. Needs the Hostel module and the Edit right.")]
    public async Task<ActionResult<Guid>> UpdateBuilding(Guid? schoolId, Guid id, UpdateHostelBuildingCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, BuildingId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await updateBuilding.Handle(request, cancellationToken));
    }

    [HttpDelete("buildings/{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Delete a hostel building")]
    [EndpointDescription("Deletes a hostel building with its rooms and wardens, unless a room has ever had a boarder. Needs the Hostel module and the Delete right.")]
    public async Task<IActionResult> DeleteBuilding(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var request = new DeleteHostelBuildingCommand { SchoolId = schoolId, BuildingId = id };
        await rules.CheckAsync(request, cancellationToken);
        await deleteBuilding.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPut("rooms/{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Edit a hostel room")]
    [EndpointDescription("Changes a room's number or bed capacity; the capacity cannot go below the beds in use. Needs the Hostel module and the Edit right.")]
    public async Task<ActionResult<Guid>> UpdateRoom(Guid? schoolId, Guid id, UpdateHostelRoomCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, RoomId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await updateRoom.Handle(request, cancellationToken));
    }

    [HttpDelete("rooms/{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Delete a hostel room")]
    [EndpointDescription("Deletes a room that has never had a boarder. Needs the Hostel module and the Delete right.")]
    public async Task<IActionResult> DeleteRoom(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var request = new DeleteHostelRoomCommand { SchoolId = schoolId, RoomId = id };
        await rules.CheckAsync(request, cancellationToken);
        await deleteRoom.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("outpasses")]
    [EndpointSummary("List hostel out-passes")]
    [EndpointDescription("Returns the out-passes of the school's campuses the user may view, newest first, optionally by campus and state. Needs the Hostel module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HostelOutPassDto>>> GetOutPasses(Guid? schoolId, Guid? campusId, OutPassStatus? status, CancellationToken cancellationToken)
    {
        var query = new GetHostelOutPassesQuery { SchoolId = schoolId, CampusId = campusId, Status = status };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getOutPasses.Handle(query, cancellationToken));
    }

    [HttpPost("outpasses")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Request a hostel out-pass")]
    [EndpointDescription("Asks for an out-pass for a boarder, to be collected by a guardian who may collect them. Needs the Hostel module and the Create right on the campus.")]
    public async Task<ActionResult<Guid>> RequestOutPass(Guid? schoolId, RequestHostelOutPassCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await requestOutPass.Handle(request, cancellationToken));
    }

    [HttpPost("outpasses/{id:guid}/authorize")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Authorize a hostel out-pass")]
    [EndpointDescription("Records the guardian's consent and authorizes a requested out-pass after a fresh check that the guardian may collect the boarder. Needs the Hostel module and the Edit right.")]
    public async Task<ActionResult<Guid>> AuthorizeOutPass(Guid? schoolId, Guid id, AuthorizeHostelOutPassCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, OutPassId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await authorizeOutPass.Handle(request, cancellationToken));
    }

    [HttpPost("outpasses/{id:guid}/return")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Close a hostel out-pass")]
    [EndpointDescription("Closes an authorized out-pass when the boarder is back. Needs the Hostel module and the Edit right.")]
    public async Task<ActionResult<Guid>> ReturnOutPass(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var request = new ReturnHostelOutPassCommand { SchoolId = schoolId, OutPassId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await returnOutPass.Handle(request, cancellationToken));
    }
}
