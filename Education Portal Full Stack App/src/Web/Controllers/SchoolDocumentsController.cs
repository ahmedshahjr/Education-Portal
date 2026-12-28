using EducationPortal.Application.Admissions.Commands.CreateSchoolDocument;
using EducationPortal.Application.Admissions.Queries.GetSchoolDocuments;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The school's admissions document checklist (EDP-29). Each action checks the module and rights first.</summary>
[Route("api/SchoolDocuments")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class SchoolDocumentsController(
    IRequestRules rules,
    GetSchoolDocumentsQueryHandler getDocuments,
    CreateSchoolDocumentCommandHandler createDocument) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<SchoolDocumentDto>>(StatusCodes.Status200OK)]
    [EndpointSummary("List the school's admissions document checklist")]
    [EndpointDescription("Needs the Admissions module and the View right.")]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var request = new GetSchoolDocumentsQuery();
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await getDocuments.Handle(request, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [EndpointSummary("Add a document to the school's checklist")]
    [EndpointDescription("Needs the Admissions module and the Create right. A name is listed once per school.")]
    public async Task<IActionResult> Create(CreateSchoolDocumentCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        var id = await createDocument.Handle(command, cancellationToken);
        return Created($"api/SchoolDocuments/{id}", id);
    }
}
