using System.Net;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Mcp.Commands.CreateApiToken;
using EducationPortal.Application.Mcp.Commands.RevokeApiToken;
using EducationPortal.Application.Mcp.Commands.SetGlobalMcp;
using EducationPortal.Application.Mcp.Commands.SetSchoolMcp;
using EducationPortal.Application.Mcp.Commands.SetSchoolMcpBlock;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Application.Users.Commands.ChangePassword;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Mcp;

/// <summary>/api/mcp over HTTP: who gets in, who does not, and the first tool (ADR-029, EDP-103).</summary>
public class McpEndpointTests : TestBase
{
    private const string ToolName = "list_enabled_modules";

    [Test]
    public async Task ShouldListAndRunAToolForAValidToken()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp School", "mcp.localhost");
        var token = await TokenAsync();
        using var client = McpClientSession.Create(school.Domain!, token.Token);

        var tools = await client.ResultAsync("tools/list");
        var call = await client.ResultAsync("tools/call", new { name = ToolName });

        tools.GetProperty("tools").EnumerateArray().Select(t => t.GetProperty("name").GetString()).ShouldContain(ToolName);
        call.GetProperty("structuredContent").GetProperty("modules").EnumerateArray()
            .Select(m => m.GetString()).ShouldContain(nameof(ModuleCode.Campus));
        (await TestApp.FindAuditEventsAsync(school.AdminAccount))
            .ShouldContain(e => e.EventType == SecurityAuditEventType.McpToolCalled && e.TargetId == token.Id.ToString());
    }

    [Test]
    public async Task ShouldRefuseAMissingWrongOrRevokedTokenTheSameWay()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp Refuse", "mcp-refuse.localhost");
        var token = await TokenAsync();
        var wrongSecret = token.Token[..^1] + (token.Token[^1] == '0' ? '1' : '0');

        await ShouldAnswerAsync(school.Domain!, null, HttpStatusCode.Unauthorized);
        await ShouldAnswerAsync(school.Domain!, "not-a-token", HttpStatusCode.Unauthorized);
        await ShouldAnswerAsync(school.Domain!, wrongSecret, HttpStatusCode.Unauthorized);

        await TestApp.SendAsync(new RevokeApiTokenCommand(token.Id));
        await ShouldAnswerAsync(school.Domain!, token.Token, HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldRefuseATokenOnAnotherSchoolsDomain()
    {
        await McpFixtures.OpenSchoolAsync("Mcp Own", "mcp-own.localhost");
        var token = await TokenAsync();
        var other = await McpFixtures.OpenSchoolAsync("Mcp Other", "mcp-other.localhost");

        await ShouldAnswerAsync(other.Domain!, token.Token, HttpStatusCode.Unauthorized);
        await ShouldAnswerAsync(TestApp.MasterDomain, token.Token, HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldEndATokenWhenThePasswordChanges()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp Password", "mcp-password.localhost");
        var token = await TokenAsync();

        using var browser = TestHttp.CreateDevelopmentSession(school.Domain!);
        (await browser.SignInAsync($"admin@{school.Domain!}", TestApp.AdministratorPassword)).EnsureSuccessStatusCode();
        (await browser.PostAsync("/api/Users/me/password", new ChangePasswordCommand
        {
            CurrentPassword = TestApp.AdministratorPassword,
            NewPassword = "Another-Passw0rd-2026!",
        })).EnsureSuccessStatusCode();

        await ShouldAnswerAsync(school.Domain!, token.Token, HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldSayWhenAccessIsOffForTheSchoolOrThePlatform()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp Switch", "mcp-switch.localhost");
        var token = await TokenAsync();

        await TestApp.SendAsync(new SetSchoolMcpCommand(false));
        await ShouldAnswerAsync(school.Domain!, token.Token, HttpStatusCode.Forbidden);

        await TestApp.SendAsync(new SetSchoolMcpCommand(true));
        await TestApp.RunAsAdministratorAsync();
        await TestApp.SendAsync(new SetSchoolMcpBlockCommand(school.PublicId, true));
        await ShouldAnswerAsync(school.Domain!, token.Token, HttpStatusCode.Forbidden);

        await TestApp.SendAsync(new SetGlobalMcpCommand(false));
        await ShouldAnswerAsync(school.Domain!, token.Token, HttpStatusCode.ServiceUnavailable);
        await ShouldAnswerAsync(school.Domain!, null, HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    public async Task ShouldRefuseAForeignOriginAnotherMethodAndALargeBody()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp Gate", "mcp-gate.localhost");
        var token = await TokenAsync();

        using var foreign = McpClientSession.Create(school.Domain!, token.Token);
        foreign.SetHeader("Origin", "https://attacker.example");
        (await foreign.RpcAsync("tools/list")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        using var client = McpClientSession.Create(school.Domain!, token.Token);
        (await client.GetAsync(McpClientSession.Path)).StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
        (await client.RpcAsync("tools/list", new { padding = new string('x', 70_000) }))
            .StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
    }

    [Test]
    public async Task ShouldIgnoreASignedInCookie()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp Cookie", "mcp-cookie.localhost");
        using var browser = TestHttp.CreateDevelopmentSession(school.Domain!);
        (await browser.SignInAsync($"admin@{school.Domain!}", TestApp.AdministratorPassword)).EnsureSuccessStatusCode();
        browser.SetHeader("Accept", "application/json, text/event-stream");

        using var response = await browser.RpcAsync("tools/list");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.ToString().ShouldBe("Bearer");
    }

    [Test]
    public async Task ShouldServeASchoolWithoutADomainOnTheMasterDomainOnly()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp Hosted", null);
        var token = await TokenAsync();

        await ShouldAnswerAsync(TestApp.MasterDomain, token.Token, HttpStatusCode.OK);
        var other = await McpFixtures.OpenSchoolAsync("Mcp Elsewhere", "mcp-elsewhere.localhost");
        await ShouldAnswerAsync(other.Domain!, token.Token, HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldRefuseATokenWhileItsOwnerIsLockedOut()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp Locked", "mcp-locked.localhost");
        var token = await TokenAsync();
        using var browser = TestHttp.CreateDevelopmentSession(school.Domain!);
        for (var attempt = 0; attempt < 10; attempt++)
        {
            await browser.SignInAsync($"admin@{school.Domain}", "Wrong-Passw0rd-2026!");
        }

        await ShouldAnswerAsync(school.Domain!, token.Token, HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldLimitHowOftenOneTokenIsUsed()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp Busy", "mcp-busy.localhost");
        var token = await TokenAsync();
        using var client = McpClientSession.Create(school.Domain!, token.Token);
        for (var call = 0; call < 60; call++)
        {
            (await client.RpcAsync("tools/list")).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using var refused = await client.RpcAsync("tools/list");

        refused.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        refused.Headers.RetryAfter.ShouldNotBeNull();
    }

    private static Task<CreatedApiTokenDto> TokenAsync() => TestApp.SendAsync<CreatedApiTokenDto>(new CreateApiTokenCommand
    {
        Name = "Client",
        CurrentPassword = TestApp.AdministratorPassword,
    });

    private static async Task ShouldAnswerAsync(string host, string? token, HttpStatusCode expected)
    {
        using var client = McpClientSession.Create(host, token);
        using var response = await client.RpcAsync("tools/list");
        response.StatusCode.ShouldBe(expected, (await response.Content.ReadAsStringAsync()).Replace("\\r\\n", "\n")[..Math.Min(3000, (await response.Content.ReadAsStringAsync()).Length)]);
    }
}
