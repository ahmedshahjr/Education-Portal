using EducationPortal.Application.Clubs.Commands.AddClubMember;
using EducationPortal.Application.Clubs.Commands.DecideClubJoinRequest;
using EducationPortal.Application.Clubs.Queries.GetClubJoinRequests;
using EducationPortal.Application.Clubs.Commands.CreateClub;
using EducationPortal.Application.Clubs.Commands.RemoveClubMember;
using EducationPortal.Application.Clubs.Commands.SetClubStatus;
using EducationPortal.Application.Clubs.Commands.UpdateClub;
using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Clubs.Queries.GetClubDetail;
using EducationPortal.Application.Clubs.Queries.GetClubs;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The co-curricular clubs of a school's campuses, their rosters and achievements (Academic setup module, EDP-62). The master tenant names the school with <c>schoolId</c>.</summary>
[Route("api/Clubs")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class ClubsController(
    IRequestRules rules,
    GetClubsQueryHandler getClubs,
    GetClubDetailQueryHandler getClubDetail,
    CreateClubCommandHandler createClub,
    AddClubMemberCommandHandler addClubMember,
    RemoveClubMemberCommandHandler removeClubMember,
    UpdateClubCommandHandler updateClub,
    SetClubStatusCommandHandler setClubStatus,
    GetClubJoinRequestsQueryHandler getClubJoinRequests,
    DecideClubJoinRequestCommandHandler decideClubJoinRequest) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List clubs")]
    [EndpointDescription("Returns the clubs of the school's campuses, or of one campus, by name. Needs the Academic setup module.")]
    public async Task<ActionResult<IReadOnlyList<ClubDto>>> GetClubs(Guid? schoolId, Guid? campusId, ClubCategory? category, bool? isActive, CancellationToken cancellationToken)
    {
        var query = new GetClubsQuery { SchoolId = schoolId, CampusId = campusId, Category = category, IsActive = isActive };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getClubs.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a club")]
    [EndpointDescription("Returns a club with its roster and the achievements logged against it. Needs the Academic setup module.")]
    public async Task<ActionResult<ClubDetailDto>> GetClub(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetClubDetailQuery { SchoolId = schoolId, ClubId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getClubDetail.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add a club")]
    [EndpointDescription("Adds a club to a campus; names are unique within a campus. Needs the Academic setup module.")]
    public async Task<ActionResult<Guid>> CreateClub(Guid? schoolId, CreateClubCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await createClub.Handle(request, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Update a club")]
    [EndpointDescription("Changes a club's name, description, category, schedule, seats and faculty advisor. Needs the Academic setup module with Edit.")]
    public async Task<IActionResult> UpdateClub(Guid? schoolId, Guid id, UpdateClubCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, ClubId = id };
        await rules.CheckAsync(request, cancellationToken);
        await updateClub.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/status")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Activate or deactivate a club")]
    [EndpointDescription("Makes a club active or inactive. An inactive club takes no new members and is never deleted. Needs the Academic setup module with Edit.")]
    public async Task<IActionResult> SetStatus(Guid? schoolId, Guid id, SetClubStatusCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, ClubId = id };
        await rules.CheckAsync(request, cancellationToken);
        await setClubStatus.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/members")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Add a club member")]
    [EndpointDescription("Puts a student on the club's roster. Needs the Academic setup module.")]
    public async Task<IActionResult> AddMember(Guid? schoolId, Guid id, AddClubMemberCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, ClubId = id };
        await rules.CheckAsync(request, cancellationToken);
        await addClubMember.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("join-requests")]
    [EndpointSummary("List pending join requests")]
    [EndpointDescription("Returns the pending requests from students to join the school's clubs, oldest first. Needs the Academic setup module.")]
    public async Task<ActionResult<IReadOnlyList<ClubJoinRequestDto>>> GetJoinRequests(Guid? schoolId, Guid? clubId, CancellationToken cancellationToken)
    {
        var query = new GetClubJoinRequestsQuery { SchoolId = schoolId, ClubId = clubId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getClubJoinRequests.Handle(query, cancellationToken));
    }

    [HttpPost("join-requests/{id:guid}/approve")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Approve a join request")]
    [EndpointDescription("Approves a student's request and puts the student on the club's roster. Needs the Academic setup module.")]
    public Task<IActionResult> ApproveJoinRequest(Guid? schoolId, Guid id, CancellationToken cancellationToken) =>
        DecideJoinRequest(schoolId, id, approve: true, cancellationToken);

    [HttpPost("join-requests/{id:guid}/reject")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Reject a join request")]
    [EndpointDescription("Rejects a student's request to join a club. Needs the Academic setup module.")]
    public Task<IActionResult> RejectJoinRequest(Guid? schoolId, Guid id, CancellationToken cancellationToken) =>
        DecideJoinRequest(schoolId, id, approve: false, cancellationToken);

    private async Task<IActionResult> DecideJoinRequest(Guid? schoolId, Guid id, bool approve, CancellationToken cancellationToken)
    {
        var command = new DecideClubJoinRequestCommand { SchoolId = schoolId, RequestId = id, Approve = approve };
        await rules.CheckAsync(command, cancellationToken);
        await decideClubJoinRequest.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/members/{studentId:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Remove a club member")]
    [EndpointDescription("Takes a student off the club's roster. Needs the Academic setup module.")]
    public async Task<IActionResult> RemoveMember(Guid? schoolId, Guid id, Guid studentId, CancellationToken cancellationToken)
    {
        var command = new RemoveClubMemberCommand { SchoolId = schoolId, ClubId = id, StudentId = studentId };
        await rules.CheckAsync(command, cancellationToken);
        await removeClubMember.Handle(command, cancellationToken);
        return NoContent();
    }
}
