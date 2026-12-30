using System.Security.Claims;
using System.Text.Encodings.Web;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace EducationPortal.Web.Mcp;

/// <summary>
/// Signs a request in from the access token in its Authorization header, and nothing else. Every refusal looks the same to
/// the client, so it tells nothing about schools or tokens (ADR-029 section 3).
/// </summary>
public sealed class McpTokenAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    McpSchoolLocator schools,
    IApiTokenVerifier verifier,
    IAccountPrincipals principals,
    IMcpCaller caller,
    ISecurityAuditLog audit)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggerFactory, encoder)
{
    private const string BearerLead = "Bearer ";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith(BearerLead, StringComparison.OrdinalIgnoreCase)
            || !ApiTokenSecret.TryParse(header[BearerLead.Length..].Trim(), out var school, out var prefix, out var secret)
            || !await schools.EnterAsync(school, Context.RequestAborted))
        {
            return AuthenticateResult.NoResult();
        }

        var verification = await verifier.VerifyAsync(prefix, secret, Context.RequestAborted);
        if (verification.Token is not { } token)
        {
            return AuthenticateResult.NoResult();
        }

        var principal = verification.Accepted ? await principals.CreateAsync(token.UserId) : null;
        if (principal is null)
        {
            await RejectAsync(token);
            return AuthenticateResult.NoResult();
        }

        caller.Set(new McpTokenContext(token.PublicId, token.Scopes, token.CampusIds));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Bearer";
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    private Task RejectAsync(ApiToken token) => audit.WriteAsync(
        SecurityAuditEventType.McpTokenRejected,
        SecurityAuditOutcome.Failure,
        actorUserId: token.UserId,
        targetType: nameof(ApiToken),
        targetId: token.PublicId.ToString());
}
