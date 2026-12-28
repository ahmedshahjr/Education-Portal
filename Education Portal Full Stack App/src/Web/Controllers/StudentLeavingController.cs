using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentStatusChanges.Common;
using EducationPortal.Application.StudentStatusChanges.Queries.GetStudentLeavingClearance;
using EducationPortal.Application.StudentStatusChanges.Queries.GetStudentTransferCertificates;
using EducationPortal.Application.StudentStatusChanges.Queries.GetTransferCertificateDocument;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>What blocks a student from leaving, and the issued Transfer Certificates of a student (EDP-30). Each action checks the module and rights first.</summary>
[Route("api/Students")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StudentLeavingController(
    IRequestRules rules,
    GetStudentLeavingClearanceQueryHandler getClearance,
    GetStudentTransferCertificatesQueryHandler getCertificates,
    GetTransferCertificateDocumentQueryHandler getCertificateDocument,
    ITransferCertificateRenderer certificateRenderer) : ApiControllerBase
{
    [HttpGet("{id:guid}/leaving-clearance")]
    [EndpointSummary("What blocks a student from leaving")]
    [EndpointDescription("Returns the library books on loan, the school assets held and the fees owed by the student. The student can leave only when all three are clear. Needs the Students module and the Approve right on each campus of the student.")]
    public async Task<ActionResult<StudentLeavingBlockersDto>> GetLeavingClearance(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetStudentLeavingClearanceQuery(id);
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getClearance.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}/transfer-certificates")]
    [EndpointSummary("The Transfer Certificates of a student")]
    [EndpointDescription("Returns the numbered Transfer Certificates issued to the student. Needs the Students module and the View right on each campus of the student.")]
    public async Task<ActionResult<IReadOnlyList<TransferCertificateItemDto>>> GetTransferCertificates(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetStudentTransferCertificatesQuery(id);
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getCertificates.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}/transfer-certificates/{number}/pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Print a Transfer Certificate")]
    [EndpointDescription("The PDF of one issued Transfer Certificate of the student. Needs the Students module and the View right on each campus of the student.")]
    public async Task<IActionResult> GetTransferCertificatePdf(Guid id, string number, CancellationToken cancellationToken)
    {
        var query = new GetTransferCertificateDocumentQuery(id, number);
        await rules.CheckAsync(query, cancellationToken);
        var content = await getCertificateDocument.Handle(query, cancellationToken);
        return File(certificateRenderer.Render(content), "application/pdf", $"{content.Number}.pdf");
    }
}
