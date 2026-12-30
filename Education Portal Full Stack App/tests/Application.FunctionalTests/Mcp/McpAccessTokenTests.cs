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
        var school = await McpFixtures.SchoolAsync("Token School", "token.localhost");

        var created = await TestApp.SendAsync<CreatedApiTokenDto>(
            new CreateApiTokenCommand { Name = " Claude ", ExpiresInDays = 30, CampusIds = [school.CampusId] });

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
        await McpFixtures.SchoolAsync("Token Rules", "token-rules.localhost");

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new CreateApiTokenCommand { Name = name, ExpiresInDays = days }));
    }

    [Test]
    public async Task ShouldRevokeATokenAndKeepItInTheList()
    {
        await McpFixtures.SchoolAsync("Revoke School", "revoke.localhost");
        var created = await TestApp.SendAsync<CreatedApiTokenDto>(new CreateApiTokenCommand { Name = "Cursor", ExpiresInDays = 1 });

        await TestApp.SendAsync(new RevokeApiTokenCommand(created.Id));
        await TestApp.SendAsync(new RevokeApiTokenCommand(created.Id));

        (await TestApp.SendAsync<IReadOnlyList<ApiTokenDto>>(new GetApiTokensQuery()))
            .ShouldHaveSingleItem().State.ShouldBe(ApiTokenState.Revoked);
    }

    [Test]
    public async Task ShouldNotLetAnotherSchoolSeeOrRevokeAToken()
    {
        await McpFixtures.SchoolAsync("Owner School", "owner-token.localhost");
        var created = await TestApp.SendAsync<CreatedApiTokenDto>(new CreateApiTokenCommand { Name = "Own", ExpiresInDays = 1 });

        var other = await McpFixtures.SchoolAsync("Other School", "other-token.localhost");

        (await TestApp.SendAsync<IReadOnlyList<ApiTokenDto>>(new GetApiTokensQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new RevokeApiTokenCommand(created.Id)));
        McpFixtures.AsAdministrator(other);
    }

    [Test]
    public async Task ShouldGiveStaffOnlyTheirOwnTokensAndRefuseThemWithoutTheRight()
    {
        var school = await McpFixtures.SchoolAsync("Staff School", "staff-token.localhost");
        var admins = await TestApp.SendAsync<CreatedApiTokenDto>(new CreateApiTokenCommand { Name = "Admin's", ExpiresInDays = 1 });

        await McpFixtures.RunAsStaffAsync(school, ModuleCode.UsersRoles, view: true);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new CreateApiTokenCommand { Name = "No right", ExpiresInDays = 1 }));
        (await TestApp.SendAsync<IReadOnlyList<ApiTokenDto>>(new GetApiTokensQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new RevokeApiTokenCommand(admins.Id)));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SetSchoolMcpCommand(true)));

        await McpFixtures.RunAsStaffAsync(school, ModuleCode.UsersRoles, view: true, create: true);
        var own = await TestApp.SendAsync<CreatedApiTokenDto>(new CreateApiTokenCommand { Name = "Own", ExpiresInDays = 1 });
        (await TestApp.SendAsync<IReadOnlyList<ApiTokenDto>>(new GetApiTokensQuery())).ShouldHaveSingleItem().Id.ShouldBe(own.Id);
    }

    [Test]
    public async Task ShouldRefuseACampusTheCreatorIsNotAssignedTo()
    {
        var school = await McpFixtures.SchoolAsync("Campus School", "campus-token.localhost");
        var second = await McpFixtures.AddCampusAsync(school, "Second");
        await McpFixtures.RunAsStaffAsync(school, ModuleCode.UsersRoles, view: true, create: true);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new CreateApiTokenCommand { Name = "Wide", ExpiresInDays = 1, CampusIds = [second.PublicId] }));
    }

    [Test]
    public async Task ShouldRefuseATokenForTheMasterTenant()
    {
        await TestApp.RunAsAdministratorAsync();

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new CreateApiTokenCommand { Name = "Everything", ExpiresInDays = 1 }));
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
