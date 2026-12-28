using EducationPortal.Application.Clubs.Commands.RecordStudentAchievement;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The achievements of students, logged by staff (Academic setup module, EDP-62). The master tenant names the school with <c>schoolId</c>.</summary>
[Route("api/StudentAchievements")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StudentAchievementsController(IRequestRules rules, RecordStudentAchievementCommandHandler recordAchievement) : ApiControllerBase
{
    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Log an achievement")]
    [EndpointDescription("Logs an achievement of a student on a campus the student is assigned to, optionally from a club of that campus. Needs the Academic setup module.")]
    public async Task<ActionResult<Guid>> RecordAchievement(Guid? schoolId, RecordStudentAchievementCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await recordAchievement.Handle(request, cancellationToken));
    }
}
