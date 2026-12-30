using System.Diagnostics.Metrics;
using System.Text.Json;
using EducationPortal.Application.Common.Diagnostics;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Tools;

/// <summary>Audits and measures a tool call. It never records the arguments or the result (ADR-029 section 8).</summary>
public interface IMcpToolRecorder
{
    Task RecordAsync(string toolName, string? errorCode, TimeSpan duration);
}

public sealed class McpToolRecorder : IMcpToolRecorder
{
    private readonly ISecurityAuditLog _audit;
    private readonly IMcpCaller _caller;
    private readonly Histogram<double> _duration;

    public McpToolRecorder(ISecurityAuditLog audit, IMcpCaller caller, IMeterFactory meters)
    {
        _audit = audit;
        _caller = caller;
        _duration = meters.Create(TelemetryNames.Application).CreateHistogram<double>("mcp.tool.duration", "s");
    }

    public async Task RecordAsync(string toolName, string? errorCode, TimeSpan duration)
    {
        var outcome = errorCode ?? "OK";
        _duration.Record(
            duration.TotalSeconds,
            new KeyValuePair<string, object?>("mcp.tool", toolName),
            new KeyValuePair<string, object?>("mcp.outcome", outcome));

        await _audit.WriteAsync(
            SecurityAuditEventType.McpToolCalled,
            errorCode is null ? SecurityAuditOutcome.Success : SecurityAuditOutcome.Failure,
            targetType: "ApiToken",
            targetId: _caller.Token?.TokenId.ToString(),
            details: JsonSerializer.Serialize(new { channel = "Mcp", tool = toolName, outcome, milliseconds = (long)duration.TotalMilliseconds }));
    }
}
