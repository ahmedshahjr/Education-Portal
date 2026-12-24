using EducationPortal.Application.Clubs.Commands.AddClubMember;
using EducationPortal.Application.Clubs.Commands.CreateClub;
using EducationPortal.Application.Clubs.Commands.RemoveClubMember;
using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Clubs.Queries.GetClubDetail;
using EducationPortal.Application.Clubs.Queries.GetClubs;
using EducationPortal.Application.Common.Security;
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
    RemoveClubMemberCommandHandler removeClubMember) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List clubs")]
    [EndpointDescription("Returns the clubs of the school's campuses, or of one campus, by name. Needs the Academic setup module.")]
    public async Task<ActionResult<IReadOnlyList<ClubDto>>> GetClubs(Guid? schoolId, Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetClubsQuery { SchoolId = schoolId, CampusId = campusId };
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
