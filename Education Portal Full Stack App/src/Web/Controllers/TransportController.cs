using EducationPortal.Application.Transport.Commands.AddRouteStop;
using EducationPortal.Application.Transport.Commands.AllocateStudentToStop;
using EducationPortal.Application.Transport.Commands.ApproveRouteChanges;
using EducationPortal.Application.Transport.Commands.AssignRouteVehicle;
using EducationPortal.Application.Transport.Commands.AssignVehicleConductor;
using EducationPortal.Application.Transport.Commands.AssignVehicleDriver;
using EducationPortal.Application.Transport.Commands.CreateTransportRoute;
using EducationPortal.Application.Transport.Commands.CreateVehicle;
using EducationPortal.Application.Transport.Commands.ReportRouteDelay;
using EducationPortal.Application.Transport.Commands.DeleteVehicle;
using EducationPortal.Application.Transport.Commands.EndStudentSeat;
using EducationPortal.Application.Transport.Commands.RecordBoarding;
using EducationPortal.Application.Transport.Queries.GetRouteAllocations;
using EducationPortal.Application.Transport.Queries.GetRouteBoardings;
using EducationPortal.Application.Transport.Queries.GetRouteRosterPdf;
using EducationPortal.Application.Transport.Commands.UpdateTransportRoute;
using EducationPortal.Application.Transport.Commands.UpdateVehicle;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Application.Transport.Queries.GetTransportRouteDetail;
using EducationPortal.Application.Transport.Queries.GetTransportRoutes;
using EducationPortal.Application.Transport.Queries.GetTransportAllocations;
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
    UpdateVehicleCommandHandler updateVehicle,
    GetTransportRoutesQueryHandler getRoutes,
    GetTransportRouteDetailQueryHandler getRouteDetail,
    CreateTransportRouteCommandHandler createRoute,
    AddRouteStopCommandHandler addRouteStop,
    AssignRouteVehicleCommandHandler assignRouteVehicle,
    AllocateStudentToStopCommandHandler allocateStudent,
    AssignVehicleDriverCommandHandler assignDriver,
    AssignVehicleConductorCommandHandler assignConductor,
    UpdateTransportRouteCommandHandler updateRoute,
    DeleteVehicleCommandHandler deleteVehicle,
    EndStudentSeatCommandHandler endStudentSeat,
    GetRouteAllocationsQueryHandler getRouteAllocations,
    GetTransportAllocationsQueryHandler getTransportAllocations,
    GetRouteRosterPdfQueryHandler getRouteRosterPdf,
    RecordBoardingCommandHandler recordBoarding,
    GetRouteBoardingsQueryHandler getRouteBoardings,
    ReportRouteDelayCommandHandler reportDelay,
    ApproveRouteChangesCommandHandler approveRouteChanges) : ApiControllerBase
{
    [HttpPost("routes/{routeId:guid}/approve")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve a route's changes")]
    [EndpointDescription("Approves the waiting changes of a route, its stops, fees and vehicle. Whoever made one of them is refused. Needs the Transport module and the Approve right on the route's campus.")]
    public async Task<IActionResult> ApproveRouteChanges(Guid? schoolId, Guid routeId, ApproveRouteChangesCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, RouteId = routeId };
        await rules.CheckAsync(request, cancellationToken);
        await approveRouteChanges.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("allocations")]
    [EndpointSummary("List student seats")]
    [EndpointDescription("Returns the student seats of the school's campuses, filtered by campus, route, vehicle and state (all, active or ended). Needs the Transport module.")]
    public async Task<ActionResult<IReadOnlyList<TransportAllocationDto>>> GetAllocations(
        Guid? schoolId, Guid? campusId, Guid? routeId, Guid? vehicleId, AllocationState state, CancellationToken cancellationToken)
    {
        var query = new GetTransportAllocationsQuery { SchoolId = schoolId, CampusId = campusId, RouteId = routeId, VehicleId = vehicleId, State = state };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getTransportAllocations.Handle(query, cancellationToken));
    }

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
    [EndpointDescription("Adds a vehicle to a campus, with its driver and conductor when they are known; plates are unique per campus. A driver or conductor needs a verified, unexpired driving licence and police clearance. Needs the Transport module.")]
    public async Task<ActionResult<Guid>> CreateVehicle(Guid? schoolId, CreateVehicleCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await createVehicle.Handle(request, cancellationToken));
    }

    [HttpPut("vehicles/{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Edit a vehicle")]
    [EndpointDescription("Changes a vehicle's plate, seats, expiry dates, driver and conductor in one save; leaving out the driver or conductor removes them. A new driver or conductor needs a verified, unexpired driving licence and police clearance, and the seats cannot drop below the ones students hold. Needs the Transport module and the Edit right.")]
    public async Task<IActionResult> UpdateVehicle(Guid? schoolId, Guid id, UpdateVehicleCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, VehicleId = id };
        await rules.CheckAsync(request, cancellationToken);
        await updateVehicle.Handle(request, cancellationToken);
        return NoContent();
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

    [HttpGet("routes/{id:guid}")]
    [EndpointSummary("Read a route")]
    [EndpointDescription("Returns one route of the school with its stops in pickup order. Needs the Transport module and the View right on its campus.")]
    public async Task<ActionResult<TransportRouteDetailDto>> GetRoute(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetTransportRouteDetailQuery { SchoolId = schoolId, RouteId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRouteDetail.Handle(query, cancellationToken));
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

    [HttpPost("routes/{id:guid}/stops")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add a route stop")]
    [EndpointDescription("Adds an ordered pickup stop to a route. Needs the Transport module and the Create right.")]
    public async Task<ActionResult<Guid>> AddStop(Guid? schoolId, Guid id, AddRouteStopCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, RouteId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await addRouteStop.Handle(request, cancellationToken));
    }

    [HttpPut("routes/{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Rename a route")]
    [EndpointDescription("Renames a route of the school. Names stay unique per campus. Needs the Transport module and the Edit right.")]
    public async Task<IActionResult> RenameRoute(Guid? schoolId, Guid id, UpdateTransportRouteCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, RouteId = id };
        await rules.CheckAsync(request, cancellationToken);
        await updateRoute.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("vehicles/{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Delete a vehicle")]
    [EndpointDescription("Deletes a vehicle that is not assigned to any route. Needs the Transport module and the Delete right.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteVehicle(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var request = new DeleteVehicleCommand { SchoolId = schoolId, VehicleId = id };
        await rules.CheckAsync(request, cancellationToken);
        await deleteVehicle.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPut("routes/{id:guid}/vehicle")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Assign a route's vehicle")]
    [EndpointDescription("Sets the vehicle that runs a route; its seat count caps the route. Needs the Transport module and the Edit right.")]
    public async Task<IActionResult> AssignVehicle(Guid? schoolId, Guid id, AssignRouteVehicleCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, RouteId = id };
        await rules.CheckAsync(request, cancellationToken);
        await assignRouteVehicle.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("routes/{id:guid}/allocations")]
    [EndpointSummary("List a route's seats")]
    [EndpointDescription("Returns the students with an open seat on a route, in stop order. Needs the Transport module and the View right on its campus.")]
    public async Task<ActionResult<IReadOnlyList<RouteAllocationDto>>> GetRouteAllocations(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetRouteAllocationsQuery { SchoolId = schoolId, RouteId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRouteAllocations.Handle(query, cancellationToken));
    }

    [HttpGet("routes/{id:guid}/roster.pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Download a route's passenger roster")]
    [EndpointDescription("Returns the open seats of a route, in stop order, as one PDF. Needs the Transport module and the View right on the route's campus.")]
    public async Task<IActionResult> GetRouteRosterPdf(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetRouteRosterPdfQuery { SchoolId = schoolId, RouteId = id };
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getRouteRosterPdf.Handle(query, cancellationToken);
        return File(content, "application/pdf", fileName);
    }

    [HttpPost("routes/{id:guid}/allocations")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Allocate a student to a stop")]
    [EndpointDescription("Gives a student a seat on a route at one of its stops, if the route has a free seat. Needs the Transport module and the Create right.")]
    public async Task<ActionResult<Guid>> AllocateStudent(Guid? schoolId, Guid id, AllocateStudentToStopCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, RouteId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await allocateStudent.Handle(request, cancellationToken));
    }

    [HttpDelete("routes/{id:guid}/allocations/{allocationId:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("End a student's seat")]
    [EndpointDescription("Ends an open seat on a route today, so the seat frees up and stops being billed from the next period. Needs the Transport module and the Delete right.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> EndStudentSeat(Guid? schoolId, Guid id, Guid allocationId, CancellationToken cancellationToken)
    {
        var request = new EndStudentSeatCommand { SchoolId = schoolId, RouteId = id, AllocationId = allocationId };
        await rules.CheckAsync(request, cancellationToken);
        await endStudentSeat.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("routes/{id:guid}/boardings")]
    [EndpointSummary("List a route's boardings for a day")]
    [EndpointDescription("Returns the boardings and drop-offs logged on a route for a UTC day (today by default), oldest first. Needs the Transport module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<RouteBoardingDto>>> GetRouteBoardings(Guid? schoolId, Guid id, DateOnly? date, CancellationToken cancellationToken)
    {
        var query = new GetRouteBoardingsQuery { SchoolId = schoolId, RouteId = id, Day = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRouteBoardings.Handle(query, cancellationToken));
    }

    [HttpPost("routes/{id:guid}/boardings")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Log a boarding or drop-off")]
    [EndpointDescription("Logs that a student with an open seat on the route got on (Boarded) or off (Dropped) the vehicle now. Needs the Transport module and the Create right.")]
    public async Task<ActionResult<Guid>> RecordBoarding(Guid? schoolId, Guid id, RecordBoardingCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, RouteId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await recordBoarding.Handle(request, cancellationToken));
    }

    [HttpPost("routes/{id:guid}/delays")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Report a route delay")]
    [EndpointDescription("Records a delay on a route and notifies the guardians of the students seated on it. Needs the Transport module and the Create right.")]
    public async Task<ActionResult<Guid>> ReportDelay(Guid? schoolId, Guid id, ReportRouteDelayCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, RouteId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await reportDelay.Handle(request, cancellationToken));
    }

    [HttpPut("vehicles/{id:guid}/driver")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Assign a vehicle's driver")]
    [EndpointDescription("Sets the driver of a vehicle. The driver needs a verified, unexpired driving licence and police clearance. Needs the Transport module and the Edit right.")]
    public async Task<IActionResult> AssignDriver(Guid? schoolId, Guid id, AssignVehicleDriverCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, VehicleId = id };
        await rules.CheckAsync(request, cancellationToken);
        await assignDriver.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPut("vehicles/{id:guid}/conductor")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Assign a vehicle's conductor")]
    [EndpointDescription("Sets the conductor of a vehicle. The conductor needs a verified, unexpired driving licence and police clearance. Needs the Transport module and the Edit right.")]
    public async Task<IActionResult> AssignConductor(Guid? schoolId, Guid id, AssignVehicleConductorCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, VehicleId = id };
        await rules.CheckAsync(request, cancellationToken);
        await assignConductor.Handle(request, cancellationToken);
        return NoContent();
    }
}
