using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentDirectory.Queries.ExportStudentDirectory;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The student directory as a CSV download (Students module, Export right, EDP-30). The export is audited.</summary>
[Route("api/Students/export")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StudentDirectoryExportController(
    IRequestRules rules,
    ExportStudentDirectoryQueryHandler exportDirectory) : ApiControllerBase
{
    [HttpGet]
    [Produces("text/csv")]
    [EndpointSummary("Export the student directory")]
    [EndpointDescription("Returns the directory of one campus as CSV, with the same filters as the list. Identity numbers are not included. Needs the Students module and the Export right on that campus. The export is audited.")]
    public async Task<IActionResult> Export(
        [FromQuery] Guid campusId,
        [FromQuery] string? search,
        [FromQuery] StudentStatus? status,
        [FromQuery] Gender? gender,
        [FromQuery] string? academicYear,
        CancellationToken cancellationToken)
    {
        var query = new ExportStudentDirectoryQuery(new GetStudentDirectoryQuery
        {
            Search = search,
            CampusId = campusId,
            Status = status,
            Gender = gender,
            AcademicYear = academicYear,
        });
        await rules.CheckAsync(query, cancellationToken);
        var export = await exportDirectory.Handle(query, cancellationToken);
        return File(System.Text.Encoding.UTF8.GetBytes(export.Csv), "text/csv; charset=utf-8", export.FileName);
    }
}
