using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Commands.CreateExamPaper;
using EducationPortal.Application.Exams.Commands.CreateExamTerm;
using EducationPortal.Application.Exams.Commands.PublishExamTerm;
using EducationPortal.Application.Exams.Commands.UnpublishExamTerm;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Exams.Queries.GetExamResults;
using EducationPortal.Application.Exams.Queries.GetExamTermBroadsheet;
using EducationPortal.Application.Exams.Queries.GetExamTermReportCards;
using EducationPortal.Application.Exams.Queries.GetExamTermResultPdf;
using EducationPortal.Application.Exams.Queries.GetExamTerms;
using EducationPortal.Application.Exams.Queries.GetMarkSheets;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Exam terms and their subject papers (EDP-36).</summary>
[Route("api/ExamTerms")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class ExamTermsController(
    IRequestRules rules,
    GetExamTermsQueryHandler getExamTerms,
    GetMarkSheetsQueryHandler getMarkSheets,
    CreateExamTermCommandHandler createExamTerm,
    CreateExamPaperCommandHandler createExamPaper,
    PublishExamTermCommandHandler publishExamTerm,
    UnpublishExamTermCommandHandler unpublishExamTerm,
    GetExamResultsQueryHandler getExamResults,
    GetExamTermResultPdfQueryHandler getExamTermResultPdf,
    GetExamTermReportCardsQueryHandler getExamTermReportCards,
    GetExamTermBroadsheetQueryHandler getExamTermBroadsheet) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List exam terms")]
    [EndpointDescription("Returns the exam terms of the campuses the user may see, with the number of papers and approved mark sheets. Needs the Exams module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<ExamTermDto>>> GetExamTerms([FromQuery] Guid? campusId = null, CancellationToken cancellationToken = default)
    {
        var query = new GetExamTermsQuery { CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getExamTerms.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Create an exam term")]
    [EndpointDescription("Creates an exam term for a campus and academic year, graded with one of the school's grading scales. Needs the Exams module and the Create right on the campus.")]
    public async Task<ActionResult<Guid>> CreateExamTerm(CreateExamTermCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await createExamTerm.Handle(command, cancellationToken));
    }

    [HttpGet("{termId:guid}/mark-sheets")]
    [EndpointSummary("List the mark sheets of an exam term")]
    [EndpointDescription("Returns the subject papers of the term with the state of each mark sheet. Needs the Exams module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MarkSheetSummaryDto>>> GetMarkSheets(Guid termId, CancellationToken cancellationToken)
    {
        var query = new GetMarkSheetsQuery { ExamTermId = termId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMarkSheets.Handle(query, cancellationToken));
    }

    [HttpPost("papers")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add a subject paper to an exam term")]
    [EndpointDescription("Adds a course's paper to the term with its date, maximum and passing marks and weight. Its draft mark sheet is created with it. Needs the Exams module and the Create right.")]
    public async Task<ActionResult<Guid>> CreateExamPaper(CreateExamPaperCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await createExamPaper.Handle(command, cancellationToken));
    }

    [HttpPost("{termId:guid}/publish")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Publish an exam term")]
    [EndpointDescription("Publishes the term once every subject paper has an approved mark sheet. Its results are then shown and its marks locked. Refused while the ExamsPublishing period lock is closed. Needs the Exams module and the Approve right.")]
    public async Task<ActionResult> PublishExamTerm(Guid termId, CancellationToken cancellationToken)
    {
        var command = new PublishExamTermCommand { ExamTermId = termId };
        await rules.CheckAsync(command, cancellationToken);
        await publishExamTerm.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("{termId:guid}/unpublish")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Take the results of an exam term back")]
    [EndpointDescription("Takes the results of a published term back with a required reason, so a mark can be corrected. The term can be published again. Refused while the ExamsPublishing period lock is closed. Needs the Exams module and the Approve right.")]
    public async Task<ActionResult> UnpublishExamTerm(Guid termId, UnpublishExamTermCommand command, CancellationToken cancellationToken)
    {
        var request = command with { ExamTermId = termId };
        await rules.CheckAsync(request, cancellationToken);
        await unpublishExamTerm.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("{termId:guid}/results")]
    [EndpointSummary("Get the results of a published exam term")]
    [EndpointDescription("Returns each student's approved marks per subject, with total and percentage. Refused until the term is published. Needs the Exams module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<ExamResultRowDto>>> GetExamResults(Guid termId, CancellationToken cancellationToken)
    {
        var query = new GetExamResultsQuery { ExamTermId = termId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getExamResults.Handle(query, cancellationToken));
    }

    [HttpGet("{termId:guid}/results/{studentId:guid}/pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Download a student's report card of a published exam term")]
    [EndpointDescription("Returns one student's report card of a published exam term as PDF, with approved marks only. Refused until the term is published. Needs the Exams module and the Export right on the term's campus.")]
    public async Task<IActionResult> GetExamTermResultPdf(Guid termId, Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetExamTermResultPdfQuery { ExamTermId = termId, StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getExamTermResultPdf.Handle(query, cancellationToken);
        return File(content, "application/pdf", fileName);
    }

    [HttpGet("{termId:guid}/report-cards")]
    [Produces("application/zip")]
    [EndpointSummary("Download the report cards of a published exam term")]
    [EndpointDescription("Returns one ZIP file with a PDF report card per student of a published exam term, or of one class and section, with approved marks only. Refused until the term is published. Needs the Exams module and the Export right on the term's campus.")]
    public async Task<IActionResult> GetExamTermReportCards(
        Guid termId, [FromQuery] ClassLevel? classLevel = null, [FromQuery] string? sectionName = null, CancellationToken cancellationToken = default)
    {
        var query = new GetExamTermReportCardsQuery { ExamTermId = termId, ClassLevel = classLevel, SectionName = sectionName };
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getExamTermReportCards.Handle(query, cancellationToken);
        return File(content, "application/zip", fileName);
    }

    [HttpGet("{termId:guid}/broadsheet")]
    [Produces("text/csv")]
    [EndpointSummary("Export the broadsheet of a published exam term as CSV")]
    [EndpointDescription("Returns the broadsheet of a published exam term, or of one class and section, as CSV: one row per student, one column per subject, the totals and the pass or fail result. Refused until the term is published. Needs the Exams module and the Export right on the term's campus.")]
    public async Task<IActionResult> GetExamTermBroadsheet(
        Guid termId, [FromQuery] ClassLevel? classLevel = null, [FromQuery] string? sectionName = null, CancellationToken cancellationToken = default)
    {
        var query = new GetExamTermBroadsheetQuery { ExamTermId = termId, ClassLevel = classLevel, SectionName = sectionName };
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getExamTermBroadsheet.Handle(query, cancellationToken);
        return File(content, "text/csv", fileName);
    }
}
