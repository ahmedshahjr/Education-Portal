using EducationPortal.Application.Admissions.Commands.RecordEnquiryDocument;
using EducationPortal.Application.Admissions.Queries.GetEnquiryDocuments;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Checklist documents received for an admission enquiry (EDP-29). Each action checks the module and rights first.</summary>
[Route("api/Admissions")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class EnquiryDocumentsController(
    IRequestRules rules,
    GetEnquiryDocumentsQueryHandler getDocuments,
    RecordEnquiryDocumentCommandHandler recordDocument) : ApiControllerBase
{
    [HttpGet("enquiries/{id:guid}/documents")]
    [ProducesResponseType<List<EnquiryDocumentStatusDto>>(StatusCodes.Status200OK)]
    [EndpointSummary("List the checklist with what the enquiry has received")]
    [EndpointDescription("Needs the Admissions module and the View right on the enquiry's campus.")]
    public async Task<IActionResult> GetDocuments(Guid id, CancellationToken cancellationToken)
    {
        var request = new GetEnquiryDocumentsQuery { EnquiryId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await getDocuments.Handle(request, cancellationToken));
    }

    [HttpPost("enquiries/{id:guid}/documents")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [EndpointSummary("Record a checklist document as received")]
    [EndpointDescription("Needs the Admissions module and the Edit right on the enquiry's campus. A document is recorded once.")]
    public async Task<IActionResult> Record(Guid id, RecordEnquiryDocumentCommand command, CancellationToken cancellationToken)
    {
        // The route names the enquiry; an id in the body is ignored.
        var request = command with { EnquiryId = id };
        await rules.CheckAsync(request, cancellationToken);
        var recordId = await recordDocument.Handle(request, cancellationToken);
        return Created($"api/Admissions/enquiries/{id}/documents/{recordId}", recordId);
    }
}
