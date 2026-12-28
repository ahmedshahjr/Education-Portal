using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Commands.ReviewMarkSheet;
using EducationPortal.Application.Exams.Commands.SubmitMarkSheet;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Exams.Queries.GetMarkSheet;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Mark sheets: the teacher's submission and the principal's approval or return (EDP-36).</summary>
[Route("api/MarkSheets")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class MarkSheetsController(
    IRequestRules rules,
    GetMarkSheetQueryHandler getMarkSheet,
    SubmitMarkSheetCommandHandler submitMarkSheet,
    ApproveMarkSheetCommandHandler approveMarkSheet,
    ReturnMarkSheetCommandHandler returnMarkSheet) : ApiControllerBase
{
    [HttpGet("{paperId:guid}")]
    [EndpointSummary("Get a mark sheet")]
    [EndpointDescription("Returns the roster of a paper with the marks entered, the class average and the pass percentage. Needs the Exams module and the View right.")]
    public async Task<ActionResult<MarkSheetDetailDto>> GetMarkSheet(Guid paperId, CancellationToken cancellationToken)
    {
        var query = new GetMarkSheetQuery { ExamPaperId = paperId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMarkSheet.Handle(query, cancellationToken));
    }

    [HttpPost("submit")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Submit a mark sheet for review")]
    [EndpointDescription("The course's teacher (or an administrator) sends the marks to the principal. The teacher's edits are locked until the sheet is returned. Needs the Exams module and the Edit right.")]
    public async Task<ActionResult> SubmitMarkSheet(SubmitMarkSheetCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await submitMarkSheet.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("approve")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve a mark sheet")]
    [EndpointDescription("Approves a submitted mark sheet; the person who submitted it cannot. Needs the Exams module and the Approve right.")]
    public async Task<ActionResult> ApproveMarkSheet(ApproveMarkSheetCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await approveMarkSheet.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("return")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Return a mark sheet for correction")]
    [EndpointDescription("Returns a submitted mark sheet to the teacher with required remarks. Needs the Exams module and the Approve right.")]
    public async Task<ActionResult> ReturnMarkSheet(ReturnMarkSheetCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await returnMarkSheet.Handle(command, cancellationToken);
        return NoContent();
    }
}
