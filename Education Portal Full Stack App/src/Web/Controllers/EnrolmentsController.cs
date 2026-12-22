using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.PromoteStudents;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Enrolments of students in class offerings (ADR-019).</summary>
[Route("api/Enrolments")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class EnrolmentsController(IRequestRules rules, EnrolStudentCommandHandler enrolStudent, PromoteStudentsCommandHandler promoteStudents) : ApiControllerBase
{
    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Enrol a student")]
    [EndpointDescription("Enrols a student of the school in a class offering, once. Needs the Academic setup module and the Create right.")]
    public async Task<ActionResult<Guid>> EnrolStudent(EnrolStudentCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await enrolStudent.Handle(command, cancellationToken));
    }

    [HttpPost("promotions")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Promote a class at year end")]
    [EndpointDescription("Moves, repeats or graduates the listed students of one class into the next academic year. Needs the Academic setup module and the Exams module with the Approve right on the campus, and the promotions period must be open.")]
    public async Task<ActionResult<PromotionResultDto>> PromoteStudents(PromoteStudentsCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await promoteStudents.Handle(command, cancellationToken));
    }
}
