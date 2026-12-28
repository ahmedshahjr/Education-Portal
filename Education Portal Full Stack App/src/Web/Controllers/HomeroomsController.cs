using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homerooms.Commands.AssignHomeroomTeacher;
using EducationPortal.Application.Homerooms.Queries.GetMyHomeroomSections;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Homeroom sections of a class on a campus and their homeroom teachers (EDP-63). The master tenant names the school with <c>schoolId</c>.</summary>
[Route("api/Homerooms")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class HomeroomsController(
    IRequestRules rules,
    AssignHomeroomTeacherCommandHandler assignHomeroomTeacher,
    GetMyHomeroomSectionsQueryHandler getMyHomeroomSections) : ApiControllerBase
{
    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Assign a homeroom teacher")]
    [EndpointDescription("Makes a teacher the homeroom teacher of one section of a class on a campus. Needs the Academic setup module.")]
    public async Task<ActionResult<Guid>> AssignTeacher(Guid? schoolId, AssignHomeroomTeacherCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await assignHomeroomTeacher.Handle(request, cancellationToken));
    }

    [HttpGet("mine")]
    [EndpointSummary("My homeroom sections")]
    [EndpointDescription("Returns the homeroom sections the signed-in teacher is the homeroom teacher of. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyHomeroomSectionDto>>> GetMine(CancellationToken cancellationToken)
    {
        var query = new GetMyHomeroomSectionsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyHomeroomSections.Handle(query, cancellationToken));
    }
}
