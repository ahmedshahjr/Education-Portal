using System.Net;
using System.Text.Json;
using EducationPortal.Application.FunctionalTests.Infrastructure;

namespace EducationPortal.Application.FunctionalTests.Mcp;

/// <summary>An AI client talking to /api/mcp on one host with one access token.</summary>
internal static class McpClientSession
{
    public const string Path = "/api/mcp";

    public static HttpSession Create(string host, string? token)
    {
        var session = TestHttp.CreateDevelopmentSession(host);
        session.SetHeader("Accept", "application/json, text/event-stream");
        if (token is not null)
        {
            session.SetHeader("Authorization", $"Bearer {token}");
        }

        return session;
    }

    public static Task<HttpResponseMessage> RpcAsync(this HttpSession session, string method, object? parameters = null) =>
        session.PostAsync(Path, new { jsonrpc = "2.0", id = 1, method, @params = parameters ?? new { } }, withAntiforgeryToken: false);

    /// <summary>The result of a call that must succeed, whether it came as JSON or as one server-sent event.</summary>
    public static async Task<JsonElement> ResultAsync(this HttpSession session, string method, object? parameters = null)
    {
        using var response = await session.RpcAsync(method, parameters);
        var text = await response.Content.ReadAsStringAsync();
        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw new InvalidOperationException($"MCP {method} answered {(int)response.StatusCode}: {text}");
        }

        var data = text.Split('\n').FirstOrDefault(line => line.StartsWith("data:", StringComparison.Ordinal));
        using var document = JsonDocument.Parse(data is null ? text : data["data:".Length..]);
        return document.RootElement.GetProperty("result").Clone();
    }
}
