using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Mcp;

internal static class McpRefusal
{
    /// <summary>A ProblemDetails answer with a code and nothing about why beyond it (SEC-WEB-06).</summary>
    public static Task WriteAsync(HttpContext context, int status, string code)
    {
        context.Response.StatusCode = status;
        var problem = new ProblemDetails { Status = status, Title = code };
        problem.Extensions["code"] = code;
        return context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }
}
