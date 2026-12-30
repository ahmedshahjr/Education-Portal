using System.Text.Json;
using System.Text.Json.Serialization;
using EducationPortal.Application.Mcp.Tools;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace EducationPortal.Web.Mcp;

/// <summary>Translates between the MCP protocol and the tool runner. No rules live here.</summary>
internal static class McpProtocolHandlers
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(), new McpTextLimitConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static async ValueTask<ListToolsResult> ListAsync(RequestContext<ListToolsRequestParams> request, CancellationToken cancellationToken)
    {
        var tools = await Runner(request.Services).ListAsync(cancellationToken);
        return new ListToolsResult
        {
            Tools = [.. tools.Select(t => new Tool
            {
                Name = t.Name,
                Title = t.Title,
                Description = t.Description,
                InputSchema = t.InputSchema,
                Annotations = new ToolAnnotations
                {
                    ReadOnlyHint = t.IsReadOnly, DestructiveHint = false, IdempotentHint = true, OpenWorldHint = false,
                },
            })],
        };
    }

    public static async ValueTask<CallToolResult> CallAsync(RequestContext<CallToolRequestParams> request, CancellationToken cancellationToken)
    {
        var arguments = request.Params?.Arguments?.ToDictionary() ?? [];
        var outcome = await Runner(request.Services).CallAsync(request.Params?.Name ?? string.Empty, arguments, cancellationToken);
        var body = outcome.IsError
            ? JsonSerializer.SerializeToElement(new { code = outcome.ErrorCode, fields = outcome.Fields.Count == 0 ? null : outcome.Fields }, Json)
            : JsonSerializer.SerializeToElement(outcome.Payload, Json);

        return new CallToolResult
        {
            IsError = outcome.IsError,
            Content = [new TextContentBlock { Text = body.GetRawText() }],
            StructuredContent = body,
        };
    }

    private static IMcpToolRunner Runner(IServiceProvider? services) =>
        services?.GetRequiredService<IMcpToolRunner>() ?? throw new InvalidOperationException("The MCP request has no services.");
}
