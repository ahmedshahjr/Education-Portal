using EducationPortal.Application.Academics.Queries.GetSections;
using EducationPortal.Application.Common.Security;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class ListSectionsTool(IRequestRules rules, GetSectionsQueryHandler handler) : McpTool<McpPageInput>
{
    public override string Name => "list_sections";

    public override string Title => "Class sections";

    public override string Description => "Lists the class sections you may see.";

    public override Type RequestType => typeof(GetSectionsQuery);

    protected override async Task<object> RunAsync(McpPageInput input, CancellationToken cancellationToken)
    {
        var query = new GetSectionsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return McpPaging.Page(await handler.Handle(query, cancellationToken), input, section => section);
    }
}
