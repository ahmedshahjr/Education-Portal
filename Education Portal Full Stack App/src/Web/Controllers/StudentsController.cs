using EducationPortal.Application.StudentDirectory.Commands.UpdateStudentProfile;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Application.StudentStatusChanges.Commands.ChangeStudentStatus;
using EducationPortal.Application.StudentDirectory.Queries.ExportStudentDirectory;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The student directory and each student's overview (Students module, EDP-30). Each action checks the module and rights first.</summary>
[Route("api/Students")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StudentsController(
    IRequestRules rules,
    GetStudentDirectoryQueryHandler getDirectory,
    GetStudentProfileQueryHandler getProfile,
    ExportStudentDirectoryQueryHandler exportDirectory,
    ChangeStudentStatusCommandHandler changeStatus,
    UpdateStudentProfileCommandHandler updateProfile) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the students")]
    [EndpointDescription("Returns the school's students enrolled on a campus the user may view, by name. Optional search, campus, status, gender, academic year, grade and section filters. Needs the Students module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<StudentDirectoryItemDto>>> GetDirectory(
        [FromQuery] string? search,
        [FromQuery] Guid? campusId,
        [FromQuery] StudentStatus? status,
        [FromQuery] Gender? gender,
        [FromQuery] string? academicYear,
        [FromQuery] ClassLevel? grade,
        [FromQuery] Guid? sectionId,
        CancellationToken cancellationToken)
    {
        var query = new GetStudentDirectoryQuery { Search = search, CampusId = campusId, Status = status, Gender = gender, AcademicYear = academicYear, Grade = grade, SectionId = sectionId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getDirectory.Handle(query, cancellationToken));
    }

    [HttpGet("export")]
    [Produces("text/csv")]
    [EndpointSummary("Export the student directory as CSV")]
    [EndpointDescription("Downloads the directory with the same search, campus and teacher limits as the list. Every export is audited with its row count. Needs the Students module and the Export right.")]
    public async Task<IActionResult> ExportDirectory(
        [FromQuery] string? search,
        [FromQuery] Guid? campusId,
        [FromQuery] StudentStatus? status,
        [FromQuery] Gender? gender,
        [FromQuery] string? academicYear,
        [FromQuery] ClassLevel? grade,
        [FromQuery] Guid? sectionId,
        CancellationToken cancellationToken)
    {
        var query = new ExportStudentDirectoryQuery { Search = search, CampusId = campusId, Status = status, Gender = gender, AcademicYear = academicYear, Grade = grade, SectionId = sectionId };
        await rules.CheckAsync(query, cancellationToken);
        var export = await exportDirectory.Handle(query, cancellationToken);
        return File(Encoding.UTF8.GetBytes(export.Csv), "text/csv; charset=utf-8", "students.csv");
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a student's overview")]
    [EndpointDescription("Returns one student's admission form and enrolments on the campuses the user may view. Needs the Students module and the View right.")]
    public async Task<ActionResult<StudentProfileDto>> GetProfile(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetStudentProfileQuery(id);
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getProfile.Handle(query, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Edit a student's profile")]
    [EndpointDescription("Corrects the name and admission form. Needs the Students module and the Edit right on each campus of the student; a new date of birth also needs the Approve right.")]
    public async Task<IActionResult> UpdateProfile(Guid id, UpdateStudentProfileCommand command, CancellationToken cancellationToken)
    {
        // The route names the student; an id in the body is ignored.
        var request = command with { StudentId = id };
        await rules.CheckAsync(request, cancellationToken);
        await updateProfile.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/status")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Suspend, reinstate, withdraw or transfer out a student")]
    [EndpointDescription("Changes a student's status with a reason and an effective date. Withdrawal and transfer out issue the next Transfer Certificate (TC-YYYY-NNNN). Needs the Students module and the Edit right; withdrawal and transfer out also need the Approve right on each campus of the student.")]
    public async Task<ActionResult<StudentStatusChangeDto>> ChangeStatus(Guid id, ChangeStudentStatusCommand command, CancellationToken cancellationToken)
    {
        // The route names the student; an id in the body is ignored.
        var request = command with { StudentId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await changeStatus.Handle(request, cancellationToken));
    }
}
