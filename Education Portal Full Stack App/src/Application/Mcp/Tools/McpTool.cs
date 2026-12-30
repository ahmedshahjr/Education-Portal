using System.Text.Json;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Tools;

/// <summary>A read tool with typed arguments: the schema comes from <typeparamref name="TInput"/> and nothing else is accepted.</summary>
public abstract class McpTool<TInput> : IMcpTool
    where TInput : class
{
    public abstract string Name { get; }

    public abstract string Title { get; }

    public abstract string Description { get; }

    public virtual IReadOnlyList<McpScope> ExtraScopes => [];

    public abstract Type RequestType { get; }

    public virtual bool IsReadOnly => true;

    public JsonElement InputSchema => McpArguments.Schema<TInput>();

    public Task<object> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments, CancellationToken cancellationToken) =>
        RunAsync(McpArguments.Bind<TInput>(arguments), cancellationToken);

    protected abstract Task<object> RunAsync(TInput input, CancellationToken cancellationToken);
}
