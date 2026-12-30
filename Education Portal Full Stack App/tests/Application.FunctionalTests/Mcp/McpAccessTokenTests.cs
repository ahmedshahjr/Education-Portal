using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Mcp.Commands.CreateApiToken;
using EducationPortal.Application.Mcp.Commands.RevokeApiToken;
using EducationPortal.Application.Mcp.Commands.SetGlobalMcp;
using EducationPortal.Application.Mcp.Commands.SetSchoolMcp;
using EducationPortal.Application.Mcp.Commands.SetSchoolMcpBlock;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Application.Mcp.Queries.GetApiTokens;
using EducationPortal.Application.Mcp.Queries.GetMcpPlatform;
using EducationPortal.Application.Mcp.Queries.GetMcpStatus;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;
using NotFoundException = Ardalis.GuardClauses.NotFoundException;

namespace EducationPortal.Application.FunctionalTests.Mcp;

/// <summary>Access tokens and the switches for AI tool access (ADR-029, EDP-102).</summary>
public class McpAccessTokenTests : TestBase
{
    [Test]
    public async Task ShouldShowTheTokenOnceAndKeepOnlyItsHash()
    {
        var school = await McpFixtures.OpenSchoolAsync("Token School", "token.localhost");

        var created = await TestApp.SendAsync<CreatedApiTokenDto>(
            Token(" Claude ", days: 30, campusIds: [school.CampusId]));

        ApiTokenSecret.TryParse(created.Token, out var schoolId, out var prefix, out var secret).ShouldBeTrue();
        schoolId.ShouldBe(school.PublicId);
        var stored = await StoredAsync(created.Id);
        stored.Prefix.ShouldBe(prefix);
        stored.SecretHash.ShouldNotContain(secret);
        ApiTokenSecret.Matches(secret, stored.SecretHash).ShouldBeTrue();

        var listed = (await TestApp.SendAsync<IReadOnlyList<ApiTokenDto>>(new GetApiTokensQuery())).ShouldHaveSingleItem();
        listed.Name.ShouldBe("Claude");
        listed.Scopes.ShouldBe([McpScope.Read]);
        listed.CampusIds.ShouldBe([school.CampusId]);
        listed.State.ShouldBe(ApiTokenState.Active);

        (await TestApp.FindAuditEventsAsync(school.AdminAccount))
            .ShouldContain(e => e.EventType == SecurityAuditEventType.McpTokenCreated && e.TargetId == created.Id.ToString());
    }

    [TestCase("", 30)]
    [TestCase("   ", 30)]
    [TestCase("Claude", 0)]
    [TestCase("Claude", 91)]
    public async Task ShouldRefuseABadNameOrLifetime(string name, int days)
    {
        await McpFixtures.OpenSchoolAsync("Token Rules", "token-rules.localhost");

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(Token(name, days: days)));
    }

    [Test]
    public async Task ShouldRevokeATokenAndKeepItInTheList()
    {
        await McpFixtures.OpenSchoolAsync("Revoke School", "revoke.localhost");
        var created = await TestApp.SendAsync<CreatedApiTokenDto>(Token("Cursor", days: 1));

        await TestApp.SendAsync(new RevokeApiTokenCommand(created.Id));
        await TestApp.SendAsync(new RevokeApiTokenCommand(created.Id));

        (await TestApp.SendAsync<IReadOnlyList<ApiTokenDto>>(new GetApiTokensQuery()))
            .ShouldHaveSingleItem().State.ShouldBe(ApiTokenState.Revoked);
    }

    [Test]
    public async Task ShouldNotLetAnotherSchoolSeeOrRevokeAToken()
    {
        await McpFixtures.OpenSchoolAsync("Owner School", "owner-token.localhost");
        var created = await TestApp.SendAsync<CreatedApiTokenDto>(Token("Own", days: 1));

        var other = await McpFixtures.OpenSchoolAsync("Other School", "other-token.localhost");

        (await TestApp.SendAsync<IReadOnlyList<ApiTokenDto>>(new GetApiTokensQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new RevokeApiTokenCommand(created.Id)));
        McpFixtures.AsAdministrator(other);
    }

    [Test]
    public async Task ShouldGiveStaffOnlyTheirOwnTokens()
    {
        var school = await McpFixtures.OpenSchoolAsync("Staff School", "staff-token.localhost");
        var admins = await TestApp.SendAsync<CreatedApiTokenDto>(Token("Admin's"));

        await McpFixtures.RunAsStaffAsync(school, ModuleCode.UsersRoles, view: true);
        (await TestApp.SendAsync<IReadOnlyList<ApiTokenDto>>(new GetApiTokensQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new RevokeApiTokenCommand(admins.Id)));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SetSchoolMcpCommand(true)));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<McpStatusDto>(new GetMcpStatusQuery()));

        var own = await TestApp.SendAsync<CreatedApiTokenDto>(Token("Own", password: TestApp.DefaultUserPassword));
        (await TestApp.SendAsync<IReadOnlyList<ApiTokenDto>>(new GetApiTokensQuery())).ShouldHaveSingleItem().Id.ShouldBe(own.Id);
    }

    [Test]
    public async Task ShouldRefuseAWrongPassword()
    {
        await McpFixtures.OpenSchoolAsync("Token Password", "token-password.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Token("Guess", password: "Wrong-password-1!")));
        (await TestApp.SendAsync<IReadOnlyList<ApiTokenDto>>(new GetApiTokensQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseATokenWhileAccessIsOff()
    {
        await McpFixtures.SchoolAsync("Token Off", "token-off.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Token("Early")));
    }

    [TestCase(McpScope.StudentsRead)]
    [TestCase(McpScope.Read, McpScope.WriteDraft)]
    public async Task ShouldRefuseScopesThatVersionOneDoesNotOffer(params McpScope[] scopes)
    {
        await McpFixtures.OpenSchoolAsync("Token Scopes", "token-scopes.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Token("Scopes", scopes: scopes)));
    }

    [Test]
    public async Task ShouldHoldNoMoreThanTheLimitOfLiveTokensPerAccount()
    {
        await McpFixtures.OpenSchoolAsync("Token Limit", "token-limit.localhost");
        CreatedApiTokenDto? first = null;
        for (var i = 0; i < ApiToken.MaxLivePerAccount; i++)
        {
            var created = await TestApp.SendAsync<CreatedApiTokenDto>(Token($"Token {i}"));
            first ??= created;
        }

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Token("One too many")));

        await TestApp.SendAsync(new RevokeApiTokenCommand(first!.Id));
        await TestApp.SendAsync(Token("Fits again"));
    }

    [Test]
    public async Task ShouldRefuseATokenForTheMasterTenant()
    {
        await TestApp.RunAsAdministratorAsync();

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(Token("Everything", days: 1)));
    }

    [Test]
    public async Task ShouldStayOffUntilThePlatformAndTheSchoolAllowIt()
    {
        var school = await McpFixtures.SchoolAsync("Switch School", "switch.localhost");
        (await IsAllowedAsync(school.Id)).ShouldBeFalse();

        await TestApp.SendAsync(new SetSchoolMcpCommand(true));
        (await IsAllowedAsync(school.Id)).ShouldBeFalse();

        await TestApp.RunAsAdministratorAsync();
        await TestApp.SendAsync(new SetGlobalMcpCommand(true));
        (await IsAllowedAsync(school.Id)).ShouldBeTrue();

        await TestApp.SendAsync(new SetSchoolMcpBlockCommand(school.PublicId, true));
        (await IsAllowedAsync(school.Id)).ShouldBeFalse();
        var platform = await TestApp.SendAsync<McpPlatformDto>(new GetMcpPlatformQuery());
        platform.GlobalEnabled.ShouldBeTrue();
        platform.Schools.ShouldContain(s => s.SchoolId == school.PublicId && s.SchoolEnabled && s.Blocked);

        McpFixtures.AsAdministrator(school);
        (await TestApp.SendAsync<McpStatusDto>(new GetMcpStatusQuery())).ShouldBe(new McpStatusDto(true, true, true));
    }

    [Test]
    public async Task ShouldKeepThePlatformSwitchesFromASchoolAdministrator()
    {
        var school = await McpFixtures.SchoolAsync("Not Master", "not-master.localhost");

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SetGlobalMcpCommand(true)));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SetSchoolMcpBlockCommand(school.PublicId, false)));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<McpPlatformDto>(new GetMcpPlatformQuery()));
    }

    private static CreateApiTokenCommand Token(
        string name, int days = 1, Guid[]? campusIds = null, string? password = null, params McpScope[] scopes) => new()
        {
            Name = name,
            ExpiresInDays = days,
            CampusIds = campusIds ?? [],
            Scopes = scopes.Length == 0 ? [McpScope.Read] : scopes,
            CurrentPassword = password ?? TestApp.AdministratorPassword,
        };

    private static async Task<bool> IsAllowedAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        return await scope.ServiceProvider.GetRequiredService<IMcpSwitches>().IsAllowedAsync(schoolId, CancellationToken.None);
    }

    private static async Task<ApiToken> StoredAsync(Guid id)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().ApiTokens.SingleAsync(t => t.PublicId == id);
    }
}
