using System.Text.Json;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Modules.Queries.GetEnabledModules;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Tools;

public sealed class ListEnabledModulesTool(IRequestRules rules, GetEnabledModulesQueryHandler handler) : IMcpTool
{
    public string Name => "list_enabled_modules";

    public string Title => "Enabled modules";

    public string Description => "Lists the modules this school may use.";

    public IReadOnlyList<McpScope> ExtraScopes => [];

    public Type RequestType => typeof(GetEnabledModulesQuery);

    public JsonElement InputSchema => McpInputSchemas.None;

    public async Task<object> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments, CancellationToken cancellationToken)
    {
        var query = new GetEnabledModulesQuery();
        await rules.CheckAsync(query, cancellationToken);
        return new { modules = await handler.Handle(query, cancellationToken) };
    }
}
