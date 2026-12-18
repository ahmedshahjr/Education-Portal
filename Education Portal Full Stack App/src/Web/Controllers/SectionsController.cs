using EducationPortal.Application.Academics.Commands.AssignTeacherToSection;
using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The sections of a class offering and the teachers assigned to them. Each use case checks its module and right on the server.</summary>
[Route("api/Sections")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class SectionsController(
    IRequestRules rules,
    CreateSectionCommandHandler createSection,
    AssignTeacherToSectionCommandHandler assignTeacher) : ApiControllerBase
{
    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add a section")]
    [EndpointDescription("Adds a section to a class offering on the offering's campus. Needs the Academic setup module and the Create right.")]
    public async Task<ActionResult<Guid>> CreateSection(CreateSectionCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await createSection.Handle(command, cancellationToken));
    }

    [HttpPost("teachers")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Assign a teacher to a section")]
    [EndpointDescription("Assigns a teacher of the school to a section. Needs the Academic setup module and the Create right.")]
    public async Task<ActionResult> AssignTeacher(AssignTeacherToSectionCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await assignTeacher.Handle(command, cancellationToken);
        return NoContent();
    }
}
