using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.PromoteStudents;
using EducationPortal.Application.Academics.Commands.SetEnrolmentRollNumber;
using EducationPortal.Application.Academics.Commands.TransferStudent;
using EducationPortal.Application.Academics.Queries.GetClassEnrolments;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Enrolments of students in class offerings (ADR-019).</summary>
[Route("api/Enrolments")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class EnrolmentsController(IRequestRules rules, EnrolStudentCommandHandler enrolStudent, PromoteStudentsCommandHandler promoteStudents, GetClassEnrolmentsQueryHandler getClassEnrolments, SetEnrolmentRollNumberCommandHandler setEnrolmentRollNumber, TransferStudentCommandHandler transferStudent) : ApiControllerBase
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

    [HttpPost("roll-numbers")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Set a student's roll number")]
    [EndpointDescription("Sets or clears (blank) the roll number of an enrolment. The roll number is unique within the class. Needs the Academic setup module and the Edit right on the class's campus.")]
    public async Task<ActionResult> SetRollNumber(SetEnrolmentRollNumberCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await setEnrolmentRollNumber.Handle(command, cancellationToken);
        return NoContent();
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

    [HttpPost("transfers")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Transfer a student to another class")]
    [EndpointDescription("Moves an active enrolment to another class offering of the school in the same year. Needs the Academic setup module and the Edit right on both campuses.")]
    public async Task<ActionResult<Guid>> TransferStudent(TransferStudentCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await transferStudent.Handle(command, cancellationToken));
    }

    [HttpGet]
    [EndpointSummary("List the students of a class")]
    [EndpointDescription("Returns the students enrolled in one class offering with each enrolment's status. Needs the Academic setup and Exams View rights on the class's campus.")]
    public async Task<ActionResult<IReadOnlyList<ClassEnrolmentDto>>> GetClassEnrolments([FromQuery] Guid classOfferingId, CancellationToken cancellationToken)
    {
        var query = new GetClassEnrolmentsQuery { ClassOfferingId = classOfferingId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getClassEnrolments.Handle(query, cancellationToken));
    }
}
