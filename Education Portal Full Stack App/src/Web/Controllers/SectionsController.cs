using EducationPortal.Application.Academics.Commands.AssignTeacherToSection;
using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.Academics.Commands.SetSectionRoster;
using EducationPortal.Application.Academics.Queries.GetClassSections;
using EducationPortal.Application.Academics.Queries.GetSectionRoster;
using EducationPortal.Application.Academics.Queries.GetSections;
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
    AssignTeacherToSectionCommandHandler assignTeacher,
    SetSectionRosterCommandHandler setRoster,
    GetSectionRosterQueryHandler getRoster,
    GetSectionsQueryHandler getSections,
    GetClassSectionsQueryHandler getClassSections) : ApiControllerBase
{
    [HttpGet("by-class/{classOfferingId:guid}")]
    [EndpointSummary("List the sections of a class")]
    [EndpointDescription("Returns the sections of the class with the ids of their students. Needs the Academic setup module and the View right on the class's campus.")]
    public async Task<ActionResult<IReadOnlyList<ClassSectionDto>>> GetClassSections(Guid classOfferingId, CancellationToken cancellationToken)
    {
        var query = new GetClassSectionsQuery { ClassOfferingId = classOfferingId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getClassSections.Handle(query, cancellationToken));
    }

    [HttpGet]
    [EndpointSummary("List the sections for the registers")]
    [EndpointDescription("Lists the sections the signed-in user may take a register for, by campus then name. A teacher sees only their assigned sections. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<SectionListItemDto>>> GetSections(CancellationToken cancellationToken)
    {
        var query = new GetSectionsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getSections.Handle(query, cancellationToken));
    }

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

    [HttpGet("{sectionId:guid}/students")]
    [EndpointSummary("List the students of a section")]
    [EndpointDescription("Returns the students of the section by name. Needs the Academic setup module and the View right on the section's campus.")]
    public async Task<ActionResult<IReadOnlyList<SectionRosterMemberDto>>> GetRoster(Guid sectionId, CancellationToken cancellationToken)
    {
        var query = new GetSectionRosterQuery { SectionId = sectionId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRoster.Handle(query, cancellationToken));
    }

    [HttpPut("{sectionId:guid}/students")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Set the students of a section")]
    [EndpointDescription("Replaces the students of a section. Each must be an active student of the section's class. Needs the Academic setup module and the Create right.")]
    public async Task<ActionResult> SetRoster(Guid sectionId, SetSectionRosterCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SectionId = sectionId };
        await rules.CheckAsync(request, cancellationToken);
        await setRoster.Handle(request, cancellationToken);
        return NoContent();
    }
}
