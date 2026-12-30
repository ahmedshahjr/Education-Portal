using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Overview.Queries.GetSchoolOverview;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class SchoolSummaryInput
{
    public Guid? CampusId { get; init; }
}

public sealed class GetSchoolSummaryTool(IRequestRules rules, GetSchoolOverviewQueryHandler handler) : McpTool<SchoolSummaryInput>
{
    public override string Name => "get_school_summary";

    public override string Title => "School summary";

    public override string Description => "Counts of students, staff and enrolments by campus.";

    public override Type RequestType => typeof(GetSchoolOverviewQuery);

    protected override async Task<object> RunAsync(SchoolSummaryInput input, CancellationToken cancellationToken)
    {
        var query = new GetSchoolOverviewQuery { CampusId = input.CampusId };
        await rules.CheckAsync(query, cancellationToken);
        return await handler.Handle(query, cancellationToken);
    }
}
