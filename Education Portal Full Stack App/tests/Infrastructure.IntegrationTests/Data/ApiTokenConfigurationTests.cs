using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>The stored form of an access token (ADR-029): no column can hold the token itself.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class ApiTokenConfigurationTests
{
    [Test]
    public void ShouldLimitTheHashColumnSoTheTokenCannotBeStoredInIt()
    {
        var token = ApiTokenSecret.Create(Guid.CreateVersion7()).Token;

        var column = Map().FindProperty(nameof(ApiToken.SecretHash))!;

        column.GetMaxLength().ShouldBe(ApiToken.HashLength);
        token.Length.ShouldBeGreaterThan(ApiToken.HashLength);
    }

    [Test]
    public void ShouldFindATokenByItsPrefixWithinOneSchool()
    {
        var index = Map().GetIndexes().Single(i => i.IsUnique);

        index.Properties.Select(p => p.Name).ShouldBe([nameof(ApiToken.SchoolId), nameof(ApiToken.Prefix)]);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("ep_mcp_x")]
    [TestCase("ep_mcp_0190f3a0000070008000000000000001_abcdef012345_short")]
    public void ShouldRefuseTextThatIsNotAToken(string? text)
    {
        ApiTokenSecret.TryParse(text, out _, out _, out _).ShouldBeFalse();
    }

    private static IMutableEntityType Map()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new ApiTokenConfiguration());
        return builder.Model.FindEntityType(typeof(ApiToken))!;
    }
}
