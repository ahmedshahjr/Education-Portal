using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Overview.Queries.GetSchoolCampusOverview;
using EducationPortal.Application.Overview.Queries.GetSchoolOverview;
using EducationPortal.Application.Overview.Queries.GetSchoolTrends;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>
/// The dashboard overviews: the master tenant's list of every school with its campuses (its administrators only), and a
/// school's own campus summary and trends for its dashboard charts.
/// </summary>
[Route("api/Overview")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class OverviewController(
    IRequestRules rules,
    GetSchoolCampusOverviewQueryHandler getOverview,
    GetSchoolOverviewQueryHandler getSchoolOverview,
    GetSchoolTrendsQueryHandler getSchoolTrends) : ApiControllerBase
{
    [HttpGet("schools")]
    [EndpointSummary("List the schools and their campuses")]
    [EndpointDescription("Returns every school with its campuses, for the master portal. Master tenant administrators only.")]
    public async Task<ActionResult<IReadOnlyList<SchoolCampusOverviewDto>>> GetSchoolCampusOverview(CancellationToken cancellationToken)
    {
        var query = new GetSchoolCampusOverviewQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getOverview.Handle(query, cancellationToken));
    }

    [HttpGet("school")]
    [EndpointSummary("Read the school's campus summary")]
    [EndpointDescription("Students, staff and active enrolments per campus of the school, for the campuses and modules the user may view. Optionally one campus.")]
    public async Task<ActionResult<SchoolOverviewDto>> GetSchoolOverview([FromQuery] Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetSchoolOverviewQuery { CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getSchoolOverview.Handle(query, cancellationToken));
    }

    [HttpGet("school/trends")]
    [EndpointSummary("Read the school's enrolment and attendance trends")]
    [EndpointDescription("New enrolments and the attendance rate per month for the last six months, for the campuses and modules the user may view. Optionally one campus.")]
    public async Task<ActionResult<SchoolTrendsDto>> GetSchoolTrends([FromQuery] Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetSchoolTrendsQuery { CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getSchoolTrends.Handle(query, cancellationToken));
    }
}
