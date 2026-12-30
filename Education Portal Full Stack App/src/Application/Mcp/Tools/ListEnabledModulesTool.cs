using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Modules.Queries.GetEnabledModules;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class NoInput;

public sealed class ListEnabledModulesTool(IRequestRules rules, GetEnabledModulesQueryHandler handler) : McpTool<NoInput>
{
    public override string Name => "list_enabled_modules";

    public override string Title => "Enabled modules";

    public override string Description => "Lists the modules this school may use.";

    public override Type RequestType => typeof(GetEnabledModulesQuery);

    protected override async Task<object> RunAsync(NoInput input, CancellationToken cancellationToken)
    {
        var query = new GetEnabledModulesQuery();
        await rules.CheckAsync(query, cancellationToken);
        return new { modules = await handler.Handle(query, cancellationToken) };
    }
}
