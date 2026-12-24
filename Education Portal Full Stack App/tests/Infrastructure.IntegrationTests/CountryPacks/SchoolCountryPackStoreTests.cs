using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Infrastructure.Data;
using Microsoft.Extensions.Caching.Memory;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.CountryPacks;

/// <summary>The per-school cache of a school's country pack (EDP-5): one load per school, dropped on invalidation, and null kept.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class SchoolCountryPackStoreTests
{
    private static readonly SchoolCountryPackDto Pakistan = new("PK", "Pakistan", 1, [], []);

    private MemoryCache _cache = null!;
    private SchoolCountryPackStore _store = null!;
    private int _loads;

    [SetUp]
    public void SetUp()
    {
        _cache = new MemoryCache(new MemoryCacheOptions());
        _store = new SchoolCountryPackStore(_cache);
        _loads = 0;
    }

    [TearDown]
    public void TearDown() => _cache.Dispose();

    [Test]
    public async Task ShouldLoadOnceForASchoolThenServeFromTheCache()
    {
        await Read(1, Pakistan);
        var again = await Read(1, Pakistan);

        again!.Code.ShouldBe("PK");
        _loads.ShouldBe(1);
    }

    [Test]
    public async Task ShouldLoadAgainAfterTheSchoolIsInvalidated()
    {
        await Read(1, Pakistan);

        _store.Invalidate(1);
        await Read(1, Pakistan);

        _loads.ShouldBe(2);
    }

    [Test]
    public async Task ShouldLoadAgainForEverySchoolAfterInvalidateAll()
    {
        await Read(1, Pakistan);
        await Read(2, Pakistan);

        _store.InvalidateAll();
        await Read(1, Pakistan);
        await Read(2, Pakistan);

        _loads.ShouldBe(4);
    }

    [Test]
    public async Task ShouldKeepAnUnboundSchoolAsNullWithoutLoadingItAgain()
    {
        (await Read(1, null)).ShouldBeNull();
        (await Read(1, Pakistan)).ShouldBeNull();

        _loads.ShouldBe(1);
    }

    [Test]
    public async Task ShouldCacheEachSchoolSeparately()
    {
        await Read(1, Pakistan);
        await Read(2, Pakistan);
        await Read(1, Pakistan);

        _loads.ShouldBe(2);
    }

    private async Task<SchoolCountryPackDto?> Read(int schoolId, SchoolCountryPackDto? loaded) =>
        await _store.GetAsync(schoolId, _ =>
        {
            _loads++;
            return Task.FromResult(loaded);
        }, CancellationToken.None);
}
