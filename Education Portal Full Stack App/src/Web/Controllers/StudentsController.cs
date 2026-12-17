using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile;
using EducationPortal.Application.Common.Security;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The student directory and each student's overview (Students module, EDP-30). Each action checks the module and rights first.</summary>
[Route("api/Students")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StudentsController(
    IRequestRules rules,
    GetStudentDirectoryQueryHandler getDirectory,
    GetStudentProfileQueryHandler getProfile) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the students")]
    [EndpointDescription("Returns the school's students enrolled on a campus the user may view, by name. Optional search text and campus. Needs the Students module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<StudentDirectoryItemDto>>> GetDirectory([FromQuery] string? search, [FromQuery] Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetStudentDirectoryQuery { Search = search, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getDirectory.Handle(query, cancellationToken));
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
}
