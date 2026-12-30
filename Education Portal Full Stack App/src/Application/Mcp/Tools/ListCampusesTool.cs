using EducationPortal.Application.Campuses.Queries.GetCampuses;
using EducationPortal.Application.Common.Security;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class ListCampusesTool(IRequestRules rules, GetCampusesQueryHandler handler) : McpTool<McpPageInput>
{
    public override string Name => "list_campuses";

    public override string Title => "Campuses";

    public override string Description => "Lists the campuses you may see.";

    public override Type RequestType => typeof(GetCampusesQuery);

    protected override async Task<object> RunAsync(McpPageInput input, CancellationToken cancellationToken)
    {
        var query = new GetCampusesQuery();
        await rules.CheckAsync(query, cancellationToken);
        return McpPaging.Page(
            await handler.Handle(query, cancellationToken),
            input,
            c => new { c.Id, c.Name, Code = c.DisplayCode, c.Kind, c.GenderPolicy });
    }
}
