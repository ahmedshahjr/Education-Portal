using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Queries.GetAssignments;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class ListHomeworkAssignmentsTool(IRequestRules rules, GetAssignmentsQueryHandler handler) : McpTool<CourseListInput>
{
    public override string Name => "list_homework_assignments";

    public override string Title => "Homework";

    public override string Description => "Lists homework assignments, newest first, without their instructions.";

    public override Type RequestType => typeof(GetAssignmentsQuery);

    protected override async Task<object> RunAsync(CourseListInput input, CancellationToken cancellationToken)
    {
        var query = new GetAssignmentsQuery { CourseId = input.CourseId };
        await rules.CheckAsync(query, cancellationToken);
        var assignments = await handler.Handle(query, cancellationToken);
        var page = McpPaging.Page(
            assignments,
            input,
            a => new { a.Id, a.CourseId, a.CampusId, a.Title, a.PublishedAt, a.DueAt, a.SubmittedCount });
        return new
        {
            page.Items,
            page.Page,
            page.PageSize,
            page.Total,
            Truncated = input.CourseId is null && assignments.Count >= GetAssignmentsQuery.AllCoursesLimit,
        };
    }
}
