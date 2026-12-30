using System.Net;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Mcp.Commands.CreateApiToken;
using EducationPortal.Application.Mcp.Common;
using Microsoft.Extensions.DependencyInjection;


using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Mcp;

/// <summary>The one write tool of v1 (EDP-105): an enquiry recorded as New, opt-in by its own scope, retry safe.</summary>
public class McpDraftEnquiryTests : TestBase
{
    private const string Tool = "create_draft_enquiry";

    [Test]
    public async Task ShouldRecordAnEnquiryAsNewForATokenWithTheWriteScope()
    {
        var school = await OpenAsync("mcp-write.localhost");
        using var client = await ClientAsync(school, [McpScope.Read, McpScope.WriteDraft]);

        var (isError, body) = await CallAsync(client, Tool, Arguments(school, "key-0001"));

        isError.ShouldBeFalse(body.GetRawText());
        body.GetProperty("status").GetString().ShouldBe("New");
        (await EnquiryCountAsync(school)).ShouldBe(1);
    }

    [Test]
    public async Task ShouldNotListTheWriteToolWithoutTheWriteScope()
    {
        var school = await OpenAsync("mcp-readonly.localhost");
        using var client = await ClientAsync(school, [McpScope.Read]);

        var (isError, body) = await CallAsync(client, Tool, Arguments(school, "key-0002"));

        isError.ShouldBeTrue();
        body.GetProperty("code").GetString().ShouldBe("FORBIDDEN");
        (await EnquiryCountAsync(school)).ShouldBe(0);
    }

    [Test]
    public async Task ShouldCreateOnlyOneEnquiryWhenTheSameKeyIsSentTwice()
    {
        var school = await OpenAsync("mcp-retry.localhost");
        using var client = await ClientAsync(school, [McpScope.Read, McpScope.WriteDraft]);

        var (_, first) = await CallAsync(client, Tool, Arguments(school, "key-0003"));
        var (isError, second) = await CallAsync(client, Tool, Arguments(school, "key-0003"));

        isError.ShouldBeFalse(second.GetRawText());
        second.GetProperty("id").GetGuid().ShouldBe(first.GetProperty("id").GetGuid());
        (await EnquiryCountAsync(school)).ShouldBe(1);
    }

    [Test]
    public async Task ShouldRefuseAKeyReusedForAnotherChild()
    {
        var school = await OpenAsync("mcp-reuse.localhost");
        using var client = await ClientAsync(school, [McpScope.Read, McpScope.WriteDraft]);
        await CallAsync(client, Tool, Arguments(school, "key-0004"));

        var (isError, body) = await CallAsync(client, Tool, Arguments(school, "key-0004", childName: "Another Child"));

        isError.ShouldBeTrue();
        body.GetProperty("code").GetString().ShouldBe("VALIDATION_FAILED");
        (await EnquiryCountAsync(school)).ShouldBe(1);
    }

    [TestCase("short")]
    [TestCase("")]
    public async Task ShouldRefuseAKeyOutsideTheLengthLimit(string key)
    {
        var school = await OpenAsync("mcp-key.localhost");
        using var client = await ClientAsync(school, [McpScope.Read, McpScope.WriteDraft]);

        var (isError, body) = await CallAsync(client, Tool, Arguments(school, key));

        isError.ShouldBeTrue();
        body.GetProperty("fields").EnumerateArray().Select(f => f.GetString()).ShouldBe(["idempotencyKey"]);
    }

    [Test]
    public async Task ShouldRefuseAnotherSchoolsCampus()
    {
        var other = await OpenAsync("mcp-campus-other.localhost");
        var school = await OpenAsync("mcp-campus-write.localhost");
        using var client = await ClientAsync(school, [McpScope.Read, McpScope.WriteDraft]);

        var (isError, body) = await CallAsync(client, Tool, Arguments(school, "key-0005", campusId: other.CampusId));

        isError.ShouldBeTrue();
        body.GetProperty("code").GetString().ShouldBe("NOT_FOUND");
        (await EnquiryCountAsync(other)).ShouldBe(0);
        (await EnquiryCountAsync(school)).ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefuseWhenTheAdmissionsModuleIsOff()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp Write Off", "mcp-write-off.localhost");
        await TestApp.SubscribeAsync(school.Id, []);
        using var client = await ClientAsync(school, [McpScope.Read, McpScope.WriteDraft]);

        var (isError, body) = await CallAsync(client, Tool, Arguments(school, "key-0006"));

        isError.ShouldBeTrue();
        body.GetProperty("code").GetString().ShouldBe("MODULE_NOT_ENABLED");
    }

    [Test]
    public async Task ShouldNotRecordTheWriteToolInTheListForAReadOnlyToken()
    {
        var school = await OpenAsync("mcp-list-write.localhost");
        using var client = await ClientAsync(school, [McpScope.Read]);

        var result = await client.ResultAsync("tools/list");

        result.GetProperty("tools").EnumerateArray().Select(t => t.GetProperty("name").GetString()).ShouldNotContain(Tool);
    }

    private static async Task<McpFixtures.School> OpenAsync(string domain)
    {
        var school = await McpFixtures.OpenSchoolAsync(domain, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Admissions]);
        return school;
    }

    private static Dictionary<string, object?> Arguments(McpFixtures.School school, string key, string childName = "Fake Child", Guid? campusId = null) =>
        new()
        {
            ["idempotencyKey"] = key,
            ["campusId"] = campusId ?? school.CampusId,
            ["channel"] = "Phone",
            ["dateOfBirth"] = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8).ToString("yyyy-MM-dd"),
            ["childName"] = childName,
            ["parentName"] = "Fake Parent",
            ["phone"] = "+15555550199",
        };

    private static async Task<int> EnquiryCountAsync(McpFixtures.School school)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<EducationPortal.Infrastructure.Data.ApplicationDbContext>();
        return context.AdmissionEnquiries.Count(e => e.SchoolId == school.Id);
    }

    private static async Task<HttpSession> ClientAsync(McpFixtures.School school, IReadOnlyList<McpScope> scopes)
    {
        var token = await TestApp.SendAsync<CreatedApiTokenDto>(new CreateApiTokenCommand
        {
            Name = "Writer",
            Scopes = scopes,
            CurrentPassword = TestApp.AdministratorPassword,
        });
        return McpClientSession.Create(school.Domain!, token.Token);
    }

    private static async Task<(bool IsError, System.Text.Json.JsonElement Body)> CallAsync(
        HttpSession client, string tool, Dictionary<string, object?> arguments)
    {
        var result = await client.ResultAsync("tools/call", new { name = tool, arguments });
        var isError = result.TryGetProperty("isError", out var flag) && flag.GetBoolean();
        return (isError, result.GetProperty("structuredContent").Clone());
    }
}
