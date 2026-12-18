using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Exams.Commands.CreateExamPaper;
using EducationPortal.Application.Exams.Commands.CreateExamTerm;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Exams.Queries.GetExamTerms;
using EducationPortal.Application.Exams.Queries.GetMarkSheets;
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
    CreateExamPaperCommandHandler createExamPaper) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List exam terms")]
    [EndpointDescription("Returns the exam terms of the campuses the user may see, with the number of papers and approved mark sheets. Needs the Exams module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<ExamTermDto>>> GetExamTerms(CancellationToken cancellationToken)
    {
        var query = new GetExamTermsQuery();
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
}
