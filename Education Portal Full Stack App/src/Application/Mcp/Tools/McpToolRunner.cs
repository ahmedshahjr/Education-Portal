using System.Diagnostics;
using System.Text.Json;
using Ardalis.GuardClauses;
using EducationPortal.Application.Common.Exceptions;
using Microsoft.Extensions.Logging;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;
using NotFoundException = Ardalis.GuardClauses.NotFoundException;

namespace EducationPortal.Application.Mcp.Tools;

/// <summary>Runs one tool call with its access check and time limit, turns failures into error codes and records it.</summary>
public interface IMcpToolRunner
{
    Task<IReadOnlyList<IMcpTool>> ListAsync(CancellationToken cancellationToken);

    Task<McpToolOutcome> CallAsync(
        string name, IReadOnlyDictionary<string, JsonElement> arguments, CancellationToken cancellationToken);
}

public sealed class McpToolRunner(
    IEnumerable<IMcpTool> tools, IMcpToolAccess access, IMcpToolRecorder recorder, ILogger<McpToolRunner> logger) : IMcpToolRunner
{
    public static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);

    public async Task<IReadOnlyList<IMcpTool>> ListAsync(CancellationToken cancellationToken)
    {
        var allowed = new List<IMcpTool>();
        foreach (var tool in tools.OrderBy(t => t.Name, StringComparer.Ordinal))
        {
            try
            {
                await access.EnsureAsync(tool, cancellationToken);
                allowed.Add(tool);
            }
            catch (Exception e) when (e is ForbiddenAccessException or ModuleNotEnabledException)
            {
                // Not listed: the caller may not use it.
            }
        }

        return allowed;
    }

    public async Task<McpToolOutcome> CallAsync(
        string name, IReadOnlyDictionary<string, JsonElement> arguments, CancellationToken cancellationToken)
    {
        var tool = tools.FirstOrDefault(t => t.Name == name);
        if (tool is null)
        {
            return McpToolOutcome.Error(McpErrorCodes.UnknownTool);
        }

        var started = Stopwatch.GetTimestamp();
        var outcome = await RunAsync(tool, arguments, cancellationToken);
        await recorder.RecordAsync(tool.Name, outcome.ErrorCode, Stopwatch.GetElapsedTime(started));
        return outcome;
    }

    /// <summary>The name the client sent the argument as.</summary>
    private static string FieldName(string key) =>
        key == "RetryId" ? "idempotencyKey" : JsonNamingPolicy.CamelCase.ConvertName(key);

    private async Task<McpToolOutcome> RunAsync(
        IMcpTool tool, IReadOnlyDictionary<string, JsonElement> arguments, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeLimit);
        try
        {
            await access.EnsureAsync(tool, limit.Token);
            return McpToolOutcome.Success(await tool.InvokeAsync(arguments, limit.Token));
        }
        catch (ModuleNotEnabledException)
        {
            return McpToolOutcome.Error(McpErrorCodes.ModuleNotEnabled);
        }
        catch (ForbiddenAccessException)
        {
            return McpToolOutcome.Error(McpErrorCodes.Forbidden);
        }
        catch (NotFoundException)
        {
            return McpToolOutcome.Error(McpErrorCodes.NotFound);
        }
        catch (ValidationException e)
        {
            return McpToolOutcome.Error(McpErrorCodes.ValidationFailed, [.. e.Errors.Keys.Select(FieldName)]);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return McpToolOutcome.Error(McpErrorCodes.Timeout);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "The AI tool {ToolName} failed.", tool.Name);
            return McpToolOutcome.Error(McpErrorCodes.Failed);
        }
    }
}
